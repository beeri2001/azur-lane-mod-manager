using AzurLaneModManager.Api;
using AzurLaneModManager.Api.Networking;

const string FirewallCommand = "firewall";

// Only "--key=value" settings go to the web host; the firewall command is read further down. (The import and remove
// commands for test catalogs are in AzurLaneModManager.Api.PrototypingApp.)
string[] settingArguments = args.Where(argument => argument.StartsWith("--")).ToArray();
string[] commandArguments = args.Where(argument => !argument.StartsWith("--")).ToArray();

await using ApiServer server = ApiServer.Factory.Create(settingArguments);

// The command only prints; the server is never started for it, so it does not listen or advertise.
if (commandArguments.Length > 0 && commandArguments[0] == FirewallCommand)
{
    PrintFirewallHelp(server.NetworkSettings);
    return;
}

await server.RunAsync();

void PrintFirewallHelp(ApiNetworkSettings networkSettings)
{
    Console.WriteLine($"Letting the phone reach the Api (port {networkSettings.Port}):");
    foreach (string line in FirewallHelp.Describe(networkSettings.Port))
        Console.WriteLine(line);
}

// Public so the integration tests can start the Api in-process through it (the class of top-level statements is internal).
public partial class Program;
