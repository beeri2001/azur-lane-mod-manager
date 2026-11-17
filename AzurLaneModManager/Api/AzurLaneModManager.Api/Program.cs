using System.Runtime.InteropServices;
using AzurLaneModManager.Api;
using AzurLaneModManager.Api.Networking;
using AzurLaneModManager.Api.Server;

const string FirewallCommand = "firewall";

// Only "--key=value" settings go to the web host; the firewall command is read further down.
// (The import and remove commands for test catalogs are in AzurLaneModManager.Api.PrototypingApp.)
IEnumerable<string> settingArgumentQuery =
    from argument in args
    where argument.StartsWith("--")
    select argument;

IEnumerable<string> commandArgumentQuery =
    from argument in args
    where !argument.StartsWith("--")
    select argument;

string[] settingArguments = settingArgumentQuery.ToArray();
string[] commandArguments = commandArgumentQuery.ToArray();

// The command only prints; the server is never started for it, so it does not listen or advertise.
if (commandArguments.Length > 0 && commandArguments[0] == FirewallCommand)
{
    await using ApiServer firewallServer = ApiServer.Factory.Create(settingArguments);
    PrintFirewallHelp(firewallServer.NetworkSettings);
    return;
}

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
    await using ApiServer server = ApiServer.Factory.Create(settingArguments);
    ending = await server.RunAsync(processStopping.Token);
}

void OnStopSignal(PosixSignalContext context) =>
    processStopping.Cancel();

void PrintFirewallHelp(ApiNetworkSettings networkSettings)
{
    Console.WriteLine($"Letting the phone reach the Api (port {networkSettings.Port}):");
    foreach (string line in FirewallHelp.Describe(networkSettings.Port))
        Console.WriteLine(line);
}

// Public so the integration tests can start the Api in-process through it (the class of top-level statements is internal).
public partial class Program;
