using System.ComponentModel;
using System.Runtime.InteropServices;
using AzurLaneModManager.Api;
using AzurLaneModManager.Api.Server;
using AzurLaneModManager.Releases;

string? startedByScript = Environment.GetEnvironmentVariable(StartScript.StartedByScriptVariable);

// A Linux release's mod server that was started directly hands over to its start script, which starts it again: without the script it could not update itself.
// The script also finishes an update that was cut off.
string? skippedScriptPath = StandaloneRelease.Factory.FindSkippedStartScript(AppContext.BaseDirectory, startedByScript, RuntimeInformation.RuntimeIdentifier);
if (skippedScriptPath is not null)
{
    try
    {
        new LinuxProcessReplacer().Replace("/bin/sh", [skippedScriptPath, .. args]);
    }
    catch (Win32Exception exception)
    {
        Console.Error.WriteLine($"The start script {skippedScriptPath} could not be started: {exception.Message}");
    }
}

// Only "--key=value" settings go to the web host; any other argument is ignored.
// (The import and remove commands for test catalogs are in AzurLaneModManager.Api.PrototypingApp.)
IEnumerable<string> settingArgumentQuery =
    from argument in args
    where argument.StartsWith("--")
    select argument;

string[] settingArguments = settingArgumentQuery.ToArray();

// A restart builds a new server in this process, which reads the settings again.
// A stop ends the process with exit code 0, so a service manager that restarts it only after a failure (systemd's Restart=on-failure) leaves it stopped.
// The process's own stop (Ctrl+C, or systemctl stop) is followed here too, since a server already stopping for a restart no longer reacts to it.
// The signal never ends the process at once, so it stops once the requests in progress have finished, and ends with exit code 0 between two servers too.
using CancellationTokenSource processStopping = new CancellationTokenSource();
using PosixSignalRegistration interruptRegistration = PosixSignalRegistration.Create(PosixSignal.SIGINT, OnStopSignal);
using PosixSignalRegistration terminateRegistration = PosixSignalRegistration.Create(PosixSignal.SIGTERM, OnStopSignal);

// Null when nothing would start the new version after an update, such as for a build from the source code.
StandaloneRelease? release = StandaloneRelease.Factory.Find(AppContext.BaseDirectory, startedByScript, RuntimeInformation.RuntimeIdentifier);
if (release is null && OperatingSystem.IsLinux())
    Console.Error.WriteLine($"This mod server cannot update itself: it does not run from a release with its start script ({ReleaseLayout.LauncherFileNames[LaunchedProgram.LinuxModServer]}).");

Task<bool> followingUpdates = Task.FromResult(false);
ServerEnding ending = ServerEnding.Restart;
while (ending == ServerEnding.Restart && !processStopping.IsCancellationRequested)
{
    // An update the last server was still unpacking when it was asked to restart: the restart then starts the new version.
    // Waiting for it also keeps two servers from unpacking into the same directory.
    if (await followingUpdates)
    {
        ending = processStopping.IsCancellationRequested ? ServerEnding.Stop : ServerEnding.Update;
        break;
    }

    await using ApiServer server = ApiServer.Factory.Create(settingArguments, new ServerHost(release?.UpdateFileKind));
    if (release is not null)
        followingUpdates = server.FollowUpdateRequestsAsync(release);

    ending = await server.RunAsync(processStopping.Token);
}

return ending == ServerEnding.Update ? StartScript.UpdateRequestedExitCode : 0;

void OnStopSignal(PosixSignalContext context)
{
    context.Cancel = true;
    processStopping.Cancel();
}

// Public so the integration tests can start the Api in-process through it (the class of top-level statements is internal).
public partial class Program;
