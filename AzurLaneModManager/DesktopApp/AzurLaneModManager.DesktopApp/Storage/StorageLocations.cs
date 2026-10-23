using AzurLaneModManager.AppStorage;
using Microsoft.Extensions.Configuration;

namespace AzurLaneModManager.DesktopApp.Storage;

/// <summary>
/// Where the desktop app keeps its own files, read from the "Storage" configuration section the way the Api reads its
/// own (<see cref="AppStorageSettings"/>). Every setting is optional: "DataDirectory" is the base (default:
/// %LocalAppData%\AzurLaneModManager\DesktopApp\Data, the directory MAUI's FileSystem.AppDataDirectory gives the app),
/// and the failed uploads' database ("FailedUploadsDatabasePath") and the previews created from mods' bundles
/// ("CreatedPreviewsDirectory"), names the Api does not use, default to places inside it but can be moved anywhere.
/// MAUI's own files (the preferences, a cache) stay in MAUI's directory whatever the settings say.
/// </summary>
public sealed class StorageLocations
{
    private const string FailedUploadsDatabasePathKey = "FailedUploadsDatabasePath";
    private const string FailedUploadsDatabaseFileName = "failed-uploads.db";
    private const string CreatedPreviewsDirectoryKey = "CreatedPreviewsDirectory";
    private const string CreatedPreviewsDirectoryName = "created-previews";

    /// <summary>
    /// The SQLite file holding the failed uploads.
    /// </summary>
    public string FailedUploadsDatabasePath { get; }

    /// <summary>
    /// The directory of the previews created from mods' bundles (<see cref="CreatedPreviewStorage"/>).
    /// </summary>
    public string CreatedPreviewsDirectory { get; }

    public StorageLocations(string failedUploadsDatabasePath, string createdPreviewsDirectory)
    {
        FailedUploadsDatabasePath = failedUploadsDatabasePath;
        CreatedPreviewsDirectory = createdPreviewsDirectory;
    }

    /// <summary>
    /// Create the directories the locations point into, so the files can be written.
    /// </summary>
    public void CreateDirectories()
    {
        Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(FailedUploadsDatabasePath))!);
        Directory.CreateDirectory(CreatedPreviewsDirectory);
    }

    /// <summary>
    /// Reads the locations from the configuration.
    /// </summary>
    public static class Factory
    {
        /// <summary>
        /// The locations in <paramref name="configuration"/>, with the desktop app's own defaults (its project's company
        /// and product).
        /// </summary>
        public static StorageLocations FromConfiguration(IConfiguration configuration)
        {
            AppStorageSettings settings = new AppStorageSettings(configuration, typeof(StorageLocations).Assembly);

            return new StorageLocations(
                settings.GetPath(FailedUploadsDatabasePathKey, FailedUploadsDatabaseFileName),
                settings.GetPath(CreatedPreviewsDirectoryKey, CreatedPreviewsDirectoryName));
        }
    }
}
