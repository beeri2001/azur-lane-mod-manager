using AzurLaneModManager.AppStorage;

namespace AzurLaneModManager.Api.Storage;

/// <summary>
/// Where the Api keeps its database and its mod library, read from the "Storage" configuration section
/// (<see cref="AppStorageSettings"/>). Every setting is optional: "DataDirectory" is the base (default:
/// %LocalAppData%\AzurLaneModManager\Api\Data), and the database file ("DatabasePath") and the mod library
/// ("ModLibraryDirectory") each default to a place inside it but can be moved anywhere. The mod library holds one
/// directory per mod, with the mod's files and its preview image in it.
/// </summary>
public sealed class StorageLocations
{
    private const string DatabasePathKey = "DatabasePath";
    private const string DatabaseFileName = "catalog.db";
    private const string ModLibraryDirectoryKey = "ModLibraryDirectory";
    private const string ModLibraryDirectoryName = "ModLibrary";

    /// <summary>
    /// The SQLite file holding the catalog.
    /// </summary>
    public string DatabasePath { get; }

    /// <summary>
    /// The directory with one directory per mod.
    /// </summary>
    public string ModLibraryDirectory { get; }

    public StorageLocations(string databasePath, string modLibraryDirectory)
    {
        DatabasePath = databasePath;
        ModLibraryDirectory = modLibraryDirectory;
    }

    /// <summary>
    /// Create the directories the locations point into, so the database and the files can be written.
    /// </summary>
    public void CreateDirectories()
    {
        Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(DatabasePath))!);
        Directory.CreateDirectory(ModLibraryDirectory);
    }

    /// <summary>
    /// Reads the locations from the configuration.
    /// </summary>
    public static class Factory
    {
        /// <summary>
        /// The locations in <paramref name="configuration"/>, with the Api's own defaults (its project's company and
        /// product), whichever program runs the Api.
        /// </summary>
        public static StorageLocations FromConfiguration(IConfiguration configuration)
        {
            AppStorageSettings settings = new AppStorageSettings(configuration, typeof(StorageLocations).Assembly);

            return new StorageLocations(
                settings.GetPath(DatabasePathKey, DatabaseFileName),
                settings.GetPath(ModLibraryDirectoryKey, ModLibraryDirectoryName));
        }
    }
}
