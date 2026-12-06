using AzurLaneModManager.AppStorage;

namespace AzurLaneModManager.Api.Storage;

/// <summary>
/// Where the Api keeps its databases, its mod library and the latest release, read from the "Storage" configuration section (<see cref="AppStorageSettings"/>).
/// Every setting is optional: "DataDirectory" is the base (default: %LocalAppData%\AzurLaneModManager\Api\Data), and the database file ("DatabasePath"), the mod
///  library ("ModLibraryDirectory"), the ship catalog's database file ("ShipDatabasePath"), the character catalog's ("CharacterDatabasePath") and the directory of
///  the latest release ("UpdatesDirectory") and of the files the phone sent to import ("GameFileImportDirectory") each default to a place inside it but can be moved
///  anywhere.
/// The mod library holds one directory per mod, with the mod's files and its preview image in it.
/// </summary>
public sealed class StorageLocations
{
    private const string DatabasePathKey = "DatabasePath";
    private const string DatabaseFileName = "catalog.db";
    private const string ModLibraryDirectoryKey = "ModLibraryDirectory";
    private const string ModLibraryDirectoryName = "ModLibrary";
    private const string ShipDatabasePathKey = "ShipDatabasePath";
    private const string ShipDatabaseFileName = "ships.db";
    private const string CharacterDatabasePathKey = "CharacterDatabasePath";
    private const string CharacterDatabaseFileName = "characters.db";
    private const string UpdatesDirectoryKey = "UpdatesDirectory";
    private const string UpdatesDirectoryName = "Updates";
    private const string GameFileImportDirectoryKey = "GameFileImportDirectory";
    private const string GameFileImportDirectoryName = "GameFileImport";

    /// <summary>
    /// The SQLite file holding the catalog.
    /// </summary>
    public string DatabasePath { get; }

    /// <summary>
    /// The directory with one directory per mod.
    /// </summary>
    public string ModLibraryDirectory { get; }

    /// <summary>
    /// The SQLite file holding the ship catalog, a copy of the ship data built into the Api.
    /// </summary>
    public string ShipDatabasePath { get; }

    /// <summary>
    /// The SQLite file holding the character catalog, a copy of the character data the Api fetched last.
    /// </summary>
    public string CharacterDatabasePath { get; }

    /// <summary>
    /// The directory with the latest release the Api found on GitHub, kept for while GitHub cannot be reached.
    /// </summary>
    public string UpdatesDirectory { get; }

    /// <summary>
    /// The directory with the game files the phone sent to import, at their game paths, until the desktop app has imported them (the pending import).
    /// </summary>
    public string GameFileImportDirectory { get; }

    public StorageLocations(string databasePath, string modLibraryDirectory, string shipDatabasePath, string characterDatabasePath, string updatesDirectory, string gameFileImportDirectory)
    {
        DatabasePath = databasePath;
        ModLibraryDirectory = modLibraryDirectory;
        ShipDatabasePath = shipDatabasePath;
        CharacterDatabasePath = characterDatabasePath;
        UpdatesDirectory = updatesDirectory;
        GameFileImportDirectory = gameFileImportDirectory;
    }

    /// <summary>
    /// Create the directories the locations point into, so the databases and the files can be written.
    /// </summary>
    public void CreateDirectories()
    {
        Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(DatabasePath))!);
        Directory.CreateDirectory(ModLibraryDirectory);
        Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(ShipDatabasePath))!);
        Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(CharacterDatabasePath))!);
        Directory.CreateDirectory(UpdatesDirectory);
        Directory.CreateDirectory(GameFileImportDirectory);
    }

    /// <summary>
    /// Reads the locations from the configuration.
    /// </summary>
    public static class Factory
    {
        /// <summary>
        /// The locations in <paramref name="configuration"/>, with the Api's own defaults (its project's company and product), whichever program runs the Api.
        /// </summary>
        public static StorageLocations FromConfiguration(IConfiguration configuration)
        {
            AppStorageSettings settings = new AppStorageSettings(configuration, typeof(StorageLocations).Assembly);

            return new StorageLocations(
                settings.GetPath(DatabasePathKey, DatabaseFileName),
                settings.GetPath(ModLibraryDirectoryKey, ModLibraryDirectoryName),
                settings.GetPath(ShipDatabasePathKey, ShipDatabaseFileName),
                settings.GetPath(CharacterDatabasePathKey, CharacterDatabaseFileName),
                settings.GetPath(UpdatesDirectoryKey, UpdatesDirectoryName),
                settings.GetPath(GameFileImportDirectoryKey, GameFileImportDirectoryName));
        }
    }
}
