using System.Runtime.InteropServices;
using AzurLaneModManager.Api;
using AzurLaneModManager.Api.Server;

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
// The server's own handling still keeps the process from ending at once, so it stops once the requests in progress have finished.
using CancellationTokenSource processStopping = new CancellationTokenSource();
using PosixSignalRegistration interruptRegistration = PosixSignalRegistration.Create(PosixSignal.SIGINT, OnStopSignal);
using PosixSignalRegistration terminateRegistration = PosixSignalRegistration.Create(PosixSignal.SIGTERM, OnStopSignal);
ServerEnding ending = ServerEnding.Restart;
while (ending == ServerEnding.Restart && !processStopping.IsCancellationRequested)
{
    await using ApiServer server = ApiServer.Factory.Create(settingArguments, new ServerHost(canUpdateItself: false));
    ending = await server.RunAsync(processStopping.Token);
}

void OnStopSignal(PosixSignalContext context) =>
    processStopping.Cancel();

// Public so the integration tests can start the Api in-process through it (the class of top-level statements is internal).
public partial class Program;
