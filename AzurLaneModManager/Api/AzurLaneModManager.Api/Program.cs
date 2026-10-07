using AzurLaneModManager.Api.Drafts;
using AzurLaneModManager.Api.Endpoints;
using AzurLaneModManager.Api.Networking;
using AzurLaneModManager.Api.Storage;
using AzurLaneModManager.ApiContract;
using AzurLaneModManager.ApiContract.Requests;
using AzurLaneModManager.Mods.Data;
using Microsoft.AspNetCore.Http.Json;

const string FirewallCommand = "firewall";

// Only "--key=value" settings go to the web host; the firewall command is read further down. (The import and remove
// commands for test catalogs are in AzurLaneModManager.Api.PrototypingApp.)
string[] settingArguments = args.Where(argument => argument.StartsWith("--")).ToArray();
string[] commandArguments = args.Where(argument => !argument.StartsWith("--")).ToArray();

WebApplicationBuilder builder = WebApplication.CreateBuilder(settingArguments);

// Machine-specific settings (such as where the database and files go) can live in a file that is not committed.
builder.Configuration.AddJsonFile("appsettings.Local.json", optional: true, reloadOnChange: false);

// Added after the local file, so that environment variables and command-line settings still win over it (a later source
// overrides an earlier one).
builder.Configuration.AddEnvironmentVariables();
builder.Configuration.AddCommandLine(settingArguments);

StorageLocations storageLocations = StorageLocations.Factory.FromConfiguration(builder.Configuration);
storageLocations.CreateDirectories();

// The phone has to reach the Api, so it listens on every network interface, on the port from the configuration.
ApiNetworkSettings networkSettings = ApiNetworkSettings.Factory.FromConfiguration(builder.Configuration);
builder.WebHost.ConfigureKestrel(options => options.ListenAnyIP(networkSettings.Port));
builder.Services.AddSingleton(networkSettings);

builder.Logging.AddFilter("Microsoft.EntityFrameworkCore", LogLevel.Warning);
builder.Services.ConfigureHttpJsonOptions(ConfigureJson);
builder.Services.AddModCatalog(storageLocations.DatabasePath);
builder.Services.AddSingleton(storageLocations);
builder.Services.AddSingleton<ModLibraryStorage>();
builder.Services.AddSingleton<ModDraftService>();

// Only the server itself advertises, not the firewall command.
bool isCommand = commandArguments.Length > 0;
if (!isCommand)
    builder.Services.AddHostedService<ApiAdvertiser>();

WebApplication app = builder.Build();

if (commandArguments.Length > 0 && commandArguments[0] == FirewallCommand)
{
    PrintFirewallHelp();
    return;
}

app.MapGet(GetIdentityRequest.Route, () => AppIdentity.Name);
app.MapModEndpoints();

app.Run();

void ConfigureJson(JsonOptions options) =>
    ApiJson.Configure(options.SerializerOptions);

void PrintFirewallHelp()
{
    Console.WriteLine($"Letting the phone reach the Api (port {networkSettings.Port}):");
    foreach (string line in FirewallHelp.Describe(networkSettings.Port))
        Console.WriteLine(line);
}

// Public so the integration tests can start the Api in-process through it (the class of top-level statements is internal).
public partial class Program;
