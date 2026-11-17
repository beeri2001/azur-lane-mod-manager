using AzurLaneModManager.Api.PrototypingApp.Importing;
using AzurLaneModManager.Api.Storage;
using AzurLaneModManager.Characters;
using AzurLaneModManager.Characters.Data;
using AzurLaneModManager.Events;
using AzurLaneModManager.Importing;
using AzurLaneModManager.Importing.Models.Planning;
using AzurLaneModManager.Importing.Planning;
using AzurLaneModManager.Mods.Directories;
using AzurLaneModManager.Mods;
using AzurLaneModManager.Mods.Data;
using AzurLaneModManager.Ships;
using AzurLaneModManager.Ships.Data;
using AzurLaneModManager.ShipsAndCharacters;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

// Commands that change the Api's catalog and mod library directly, while the Api does not run, to build test catalogs on the PC.
// The apps never use them: they go through the Api's endpoints.
const string ImportCommand = "import";
const string RemoveCommand = "remove";

// Every "--key=value" argument is a setting (such as --Storage:DataDirectory=...), and the arguments without "--" are the command and its arguments.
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

// The Api's settings in the Api's order, so both use the same catalog unless told otherwise: the Api's settings files (the project reference copies them next to
//  this program), then environment variables, then the command line.
IConfiguration configuration = new ConfigurationBuilder()
    .SetBasePath(AppContext.BaseDirectory)
    .AddJsonFile("appsettings.json", optional: true, reloadOnChange: false)
    .AddJsonFile("appsettings.Local.json", optional: true, reloadOnChange: false)
    .AddEnvironmentVariables()
    .AddCommandLine(settingArguments)
    .Build();

StorageLocations storageLocations = StorageLocations.Factory.FromConfiguration(configuration);

ServiceCollection services = new ServiceCollection();
services.AddModCatalog(storageLocations.DatabasePath);
services.AddShipCatalog(storageLocations.ShipDatabasePath);
services.AddCharacterCatalog(storageLocations.CharacterDatabasePath);
services.AddSingleton(storageLocations);
services.AddSingleton<ModDirectoryLayout>();
services.AddSingleton<ModLibraryStorage>();
// Nothing here runs on a main thread, and a failing handler is a fault the command should stop on.
services.AddSingleton<IEventBus>(new EventBus(null, exception => throw exception));
services.AddSingleton<ShipService>();
services.AddSingleton<CharacterService>();
services.AddSingleton<ShipAndCharacterService>();
services.AddImporting();
services.AddSingleton<ModImporter>();
await using ServiceProvider serviceProvider = services.BuildServiceProvider();

string? command = commandArguments.FirstOrDefault();

if (command == ImportCommand)
    await RunImportAsync();
else if (command == RemoveCommand)
    await RunRemoveAsync();
else
    PrintUsage();

void PrintUsage()
{
    Console.WriteLine("Usage:");
    Console.WriteLine($"  {ImportCommand} <directory or file>");
    Console.WriteLine("      imports the mods the importer finds, except those that need a review");
    Console.WriteLine($"  {RemoveCommand} <mod name>");
    Console.WriteLine("      deletes a mod's files and takes it out of the catalog");
    Console.WriteLine("They use the Api's catalog; a setting such as --Storage:DataDirectory=<directory> chooses another one.");
}

// import <directory or file>: the importer's planner recognizes the layout
async Task RunImportAsync()
{
    if (commandArguments.Length != 2)
    {
        PrintUsage();
        return;
    }

    string path = commandArguments[1];

    Console.WriteLine($"Importing '{path}'");
    Console.WriteLine($"  database: {storageLocations.DatabasePath}");
    Console.WriteLine($"  mod library: {storageLocations.ModLibraryDirectory}");

    // The ships and characters the Api fetched last: the plan depends on them, so there is no import before the Api has fetched the ships.
    IReadOnlyList<Ship> ships = await serviceProvider.GetRequiredService<ShipCatalogStore>().GetShipsAsync(CancellationToken.None);
    IReadOnlyList<Character> characters = await serviceProvider.GetRequiredService<CharacterCatalogStore>().GetCharactersAsync(CancellationToken.None);
    Console.WriteLine($"  ships: {ships.Count}, characters: {characters.Count}");
    if (ships.Count == 0)
    {
        Console.WriteLine("The data directory holds no ships: start the Api on it once, so it fetches the ship and skin lists, and import again.");
        Environment.ExitCode = 1;
        return;
    }

    serviceProvider.GetRequiredService<ShipService>().Show(ships);
    serviceProvider.GetRequiredService<CharacterService>().Show(characters);

    ImportPlan plan;
    try
    {
        plan = serviceProvider.GetRequiredService<ImportPlanner>().Plan(path, null);
    }
    catch (Exception exception) when (exception is DirectoryNotFoundException or FileNotFoundException)
    {
        Console.WriteLine($"There is no directory or file at '{path}'.");
        Environment.ExitCode = 1;
        return;
    }

    foreach (ImportIssue issue in plan.Issues)
        PrintImportIssue(issue);

    storageLocations.CreateDirectories();
    ImportReport report = await serviceProvider.GetRequiredService<ModImporter>().ImportAsync(plan, new SynchronousProgress<ModImportResult>(PrintModImportResult));

    IEnumerable<Mod> importedModQuery =
        from result in report.Results
        where result.Mod is not null
        select result.Mod!;

    List<Mod> importedMods = importedModQuery.ToList();
    int importedFiles = importedMods.Sum(mod => mod.Files.Count);
    long importedBytes = importedMods.Sum(mod => mod.Files.Sum(file => file.ContentLength));
    int invalidItems = plan.Issues.Count(issue => issue.Kind == ImportIssueKind.Invalid);
    int notRecognizedItems = plan.Issues.Count(issue => issue.Kind == ImportIssueKind.NotRecognized);
    int ignoredItems = plan.Issues.Count(issue => issue.Kind == ImportIssueKind.Ignored);
    int needsReview = report.Count(ModImportOutcome.NeedsReview);
    int failed = report.Count(ModImportOutcome.Failed);

    Console.WriteLine($"Done: {importedMods.Count} mods ({importedFiles} files, {importedBytes / (1024 * 1024)} MB) imported, {report.Count(ModImportOutcome.AlreadyInCatalog)} already there, {needsReview} need a review, {failed} failed; {invalidItems} invalid, {notRecognizedItems} not recognized and {ignoredItems} ignored files or directories.");

    // What is wrong or needs a review is not imported, but the rest still is; the failure exit code makes sure it is noticed.
    if (invalidItems > 0 || needsReview > 0 || failed > 0)
    {
        Console.WriteLine("Not everything was imported, see the INVALID / NEEDS REVIEW / FAILED lines above.");
        Environment.ExitCode = 1;
    }
}

void PrintImportIssue(ImportIssue issue)
{
    string detail = issue.Detail is null ? string.Empty : $" ({issue.Detail})";

    if (issue.Kind == ImportIssueKind.Invalid)
        Console.WriteLine($"INVALID (not imported): {issue.Path}: {issue.Reason}{detail}");
    else if (issue.Kind == ImportIssueKind.NotRecognized)
        Console.WriteLine($"not recognized: {issue.Path}: {issue.Reason}{detail}");
}

void PrintModImportResult(ModImportResult result)
{
    string name = result.ProposedMod.ModDraft.Name;

    switch (result.Outcome)
    {
        case ModImportOutcome.Imported:
            Mod mod = result.Mod!;
            string subCategory = mod.SubCategory is null ? string.Empty : $"/{mod.SubCategory}";
            Console.WriteLine($"imported: {name} [{mod.Category}{subCategory}], {mod.Files.Count} file(s)");
            break;

        case ModImportOutcome.AlreadyInCatalog:
            Console.WriteLine($"skipped (already in the catalog): {name}");
            break;

        case ModImportOutcome.NeedsReview:
            Console.WriteLine($"NEEDS REVIEW (not imported): {name}: {string.Join(", ", result.ProposedMod.ManualReviewReasons)}");
            break;

        case ModImportOutcome.Failed:
            Console.WriteLine($"FAILED: {name}: {result.Failure!.Message}");
            break;
    }
}

// remove <mod name>: deletes the mod's stored files and takes it out of the catalog
async Task RunRemoveAsync()
{
    if (commandArguments.Length != 2)
    {
        PrintUsage();
        return;
    }

    string modName = commandArguments[1];
    ModCatalogStore modCatalogStore = serviceProvider.GetRequiredService<ModCatalogStore>();

    Mod? mod = await modCatalogStore.FindModByNameAsync(modName);
    if (mod is null)
    {
        Console.WriteLine($"There is no mod named '{modName}'.");
        Environment.ExitCode = 1;
        return;
    }

    // The files go first: when one cannot be deleted (in use, for example while a phone is downloading it) the mod stays in the catalog, so no directory is left
    //  behind without an entry, and the command can simply be run again.
    try
    {
        serviceProvider.GetRequiredService<ModLibraryStorage>().DeleteMod(mod);
    }
    catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
    {
        Console.WriteLine($"Could not delete the files of '{mod.Name}': {exception.Message}");
        Console.WriteLine("The mod is still in the catalog. Close whatever uses its files and run remove again.");
        Environment.ExitCode = 1;
        return;
    }

    await modCatalogStore.RemoveModAsync(mod.Id);

    Console.WriteLine($"Removed '{mod.Name}' with {mod.Files.Count} file(s).");
}
