namespace AzurLaneModManager.Api.Storage;

/// <summary>
/// Where the Api keeps its database and its files, read from the <c>Storage</c> configuration section. Every setting
/// is optional: <c>DataDirectory</c> is the base (default: <c>%LocalAppData%\AzurLaneModManager\Api</c>), and the
/// database file, the mod files and the preview images each default to a place inside it but can be moved anywhere.
/// </summary>
public sealed class StorageLocations
{
    private const string SectionName = "Storage";
    private const string DatabaseFileName = "catalog.db";
    private const string ModFilesFolderName = "ModLibrary";
    private const string PreviewImagesFolderName = "PreviewImages";

    /// <summary>
    /// The SQLite file holding the catalog.
    /// </summary>
    public string DatabasePath { get; }

    /// <summary>
    /// Where the mod files' bytes are kept.
    /// </summary>
    public string ModFilesDirectory { get; }

    public string PreviewImagesDirectory { get; }

    public StorageLocations(string databasePath, string modFilesDirectory, string previewImagesDirectory)
    {
        DatabasePath = databasePath;
        ModFilesDirectory = modFilesDirectory;
        PreviewImagesDirectory = previewImagesDirectory;
    }

    public static StorageLocations FromConfiguration(IConfiguration configuration)
    {
        IConfigurationSection section = configuration.GetSection(SectionName);
        string defaultDataDirectory = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "AzurLaneModManager", "Api");
        string dataDirectory = ValueOrDefault(section["DataDirectory"], defaultDataDirectory);

        return new StorageLocations(
            ValueOrDefault(section["DatabasePath"], Path.Combine(dataDirectory, DatabaseFileName)),
            ValueOrDefault(section["ModFilesDirectory"], Path.Combine(dataDirectory, ModFilesFolderName)),
            ValueOrDefault(section["PreviewImagesDirectory"], Path.Combine(dataDirectory, PreviewImagesFolderName)));
    }

    /// <summary>
    /// Create the folders the locations point into, so the database and the files can be written.
    /// </summary>
    public void CreateDirectories()
    {
        Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(DatabasePath))!);
        Directory.CreateDirectory(ModFilesDirectory);
        Directory.CreateDirectory(PreviewImagesDirectory);
    }

    private static string ValueOrDefault(string? value, string defaultValue)
    {
        return string.IsNullOrWhiteSpace(value) ? defaultValue : Environment.ExpandEnvironmentVariables(value.Trim());
    }
}
