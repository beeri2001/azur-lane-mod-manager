namespace AzurLaneModManager.Api.Storage;

/// <summary>
/// Where the Api keeps its database and its mod library, read from the "Storage" configuration section. Every setting
/// is optional: "DataDirectory" is the base (default: the AzurLaneModManager\Api directory in the local application data),
/// and the database file ("DatabasePath") and the mod library ("ModLibraryDirectory") each default to a place inside it
/// but can be moved anywhere. The mod library holds one directory per mod, with the mod's files and its preview image in
/// it.
/// </summary>
public sealed class StorageLocations
{
    private const string SectionName = "Storage";
    private const string DatabaseFileName = "catalog.db";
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

    private static string ValueOrDefault(string? value, string defaultValue) =>
        string.IsNullOrWhiteSpace(value) ? defaultValue : Environment.ExpandEnvironmentVariables(value.Trim());

    /// <summary>
    /// Reads the locations from the configuration.
    /// </summary>
    public static class Factory
    {
        public static StorageLocations FromConfiguration(IConfiguration configuration)
        {
            IConfigurationSection section = configuration.GetSection(SectionName);
            string defaultDataDirectory = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "AzurLaneModManager", "Api");
            string dataDirectory = ValueOrDefault(section["DataDirectory"], defaultDataDirectory);

            return new StorageLocations(
                ValueOrDefault(section["DatabasePath"], Path.Combine(dataDirectory, DatabaseFileName)),
                ValueOrDefault(section["ModLibraryDirectory"], Path.Combine(dataDirectory, ModLibraryDirectoryName)));
        }
    }
}
