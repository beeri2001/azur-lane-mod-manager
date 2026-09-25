using System.Text.Json.Serialization;
using AzurLaneModManager.Api.Endpoints;
using AzurLaneModManager.Api.Importing;
using AzurLaneModManager.Api.Networking;
using AzurLaneModManager.Api.Storage;
using AzurLaneModManager.Core;
using AzurLaneModManager.Core.Discovery;
using AzurLaneModManager.Core.Mods;
using AzurLaneModManager.Data;
using Microsoft.AspNetCore.Http.Json;

const string ImportCommand = "import";
const string FormatsCommand = "formats";
const string RemoveCommand = "remove";
const string FirewallCommand = "firewall";

// The formats a folder of mods can be in. There is no standard layout, so a new one is added here when it turns up.
IModFolderFormat[] formats = [new TypedBundleFoldersFormat(), new LoadingBackgroundFilesFormat()];

// Only "--key=value" settings go to the web host; the import command's own arguments are read further down.
string[] settingArguments = args.Where(argument => argument.StartsWith("--")).ToArray();
string[] commandArguments = args.Where(argument => !argument.StartsWith("--")).ToArray();

WebApplicationBuilder builder = WebApplication.CreateBuilder(settingArguments);

// Machine-specific settings (such as where the database and files go) can live in a file that is not committed.
builder.Configuration.AddJsonFile("appsettings.Local.json", optional: true, reloadOnChange: false);

StorageLocations storageLocations = StorageLocations.FromConfiguration(builder.Configuration);
storageLocations.CreateDirectories();

// The phone has to reach the Api, so it listens on every network interface, on the port from the configuration.
ApiNetworkSettings networkSettings = ApiNetworkSettings.FromConfiguration(builder.Configuration);
builder.WebHost.ConfigureKestrel(options => options.ListenAnyIP(networkSettings.Port));
builder.Services.AddSingleton(networkSettings);

builder.Logging.AddFilter("Microsoft.EntityFrameworkCore", LogLevel.Warning);
builder.Services.ConfigureHttpJsonOptions(ConfigureJson);
builder.Services.AddModCatalog(storageLocations.DatabasePath);
builder.Services.AddSingleton(storageLocations);
builder.Services.AddSingleton<ModLibraryStorage>();
builder.Services.AddSingleton<ModImporter>();

// Only the server itself advertises, not the import and remove commands.
bool isCommand = commandArguments.Length > 0;
if (!isCommand)
    builder.Services.AddHostedService<ApiAdvertiser>();

WebApplication app = builder.Build();

if (commandArguments.Length > 0 && commandArguments[0] == FormatsCommand)
{
    PrintFormats();
    return;
}

if (commandArguments.Length > 0 && commandArguments[0] == FirewallCommand)
{
    PrintFirewallHelp();
    return;
}

if (commandArguments.Length > 0 && commandArguments[0] == ImportCommand)
{
    await RunImportAsync();
    return;
}

if (commandArguments.Length > 0 && commandArguments[0] == RemoveCommand)
{
    await RunRemoveAsync();
    return;
}

app.MapGet(ApiDiscovery.IdentityPath, () => AppIdentity.Name);
app.MapModEndpoints();

app.Run();

void ConfigureJson(JsonOptions options)
{
    options.SerializerOptions.Converters.Add(new JsonStringEnumConverter());
}

void PrintFirewallHelp()
{
    Console.WriteLine($"Letting the phone reach the Api (port {networkSettings.Port}):");
    foreach (string line in FirewallHelp.Describe(networkSettings.Port))
        Console.WriteLine(line);
}

void PrintFormats()
{
    Console.WriteLine("Formats for the import command:");
    foreach (IModFolderFormat format in formats)
        Console.WriteLine($"  {format.Name}: {format.Description}");
}

// remove <mod name>: takes the mod out of the catalog and deletes its stored files
async Task RunRemoveAsync()
{
    if (commandArguments.Length != 2)
    {
        Console.WriteLine("Usage: remove <mod name>");
        return;
    }

    Mod? removedMod = await app.Services.GetRequiredService<ModCatalogStore>().RemoveModAsync(commandArguments[1]);
    if (removedMod is null)
    {
        Console.WriteLine($"There is no mod named '{commandArguments[1]}'.");
        Environment.ExitCode = 1;
        return;
    }

    ModLibraryStorage modLibraryStorage = app.Services.GetRequiredService<ModLibraryStorage>();
    foreach (ModFile file in removedMod.Files)
        modLibraryStorage.DeleteFile(file.Id);

    if (removedMod.HasPreviewImage)
        modLibraryStorage.DeletePreview(removedMod.Id);

    Console.WriteLine($"Removed '{removedMod.Name}' with {removedMod.Files.Count} file(s).");
}

// import <format> <folder>
async Task RunImportAsync()
{
    if (commandArguments.Length != 3)
    {
        Console.WriteLine($"Usage: import <format> <folder>   (see the '{FormatsCommand}' command for the formats)");
        return;
    }

    IModFolderFormat? format = formats.FirstOrDefault(candidate => candidate.Name == commandArguments[1]);
    string folder = commandArguments[2];

    if (format is null)
    {
        Console.WriteLine($"Unknown format '{commandArguments[1]}'.");
        PrintFormats();
        return;
    }

    if (!Directory.Exists(folder))
    {
        Console.WriteLine($"The folder '{folder}' does not exist.");
        return;
    }

    Console.WriteLine($"Importing '{folder}' as {format.Name}");
    Console.WriteLine($"  database: {storageLocations.DatabasePath}");
    Console.WriteLine($"  mod files: {storageLocations.ModFilesDirectory}");

    ImportReport report = await app.Services.GetRequiredService<ModImporter>().ImportAsync(format, folder, new Progress<string>(Console.WriteLine));

    Console.WriteLine($"Done: {report.ImportedMods} mods ({report.ImportedFiles} files, {report.ImportedBytes / (1024 * 1024)} MB) imported, {report.SkippedExistingMods} already there, {report.SkippedFolders} folders with nothing to import, {report.InvalidMods} invalid, {report.FailedMods} failed.");

    // A wrong folder in a pack is not imported, but the rest still is; the failure exit code makes sure it is noticed.
    if (report.HasProblems)
    {
        Console.WriteLine("Some folders were not imported, see the INVALID / FAILED lines above.");
        Environment.ExitCode = 1;
    }
}
