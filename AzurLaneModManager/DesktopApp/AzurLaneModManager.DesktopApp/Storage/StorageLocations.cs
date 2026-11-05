using AzurLaneModManager.AppStorage;
using Microsoft.Extensions.Configuration;

namespace AzurLaneModManager.DesktopApp.Storage;

/// <summary>
/// Where the desktop app keeps its own files, read from the "Storage" configuration section the way the Api reads its
/// own (<see cref="AppStorageSettings"/>). Every setting is optional: "DataDirectory" is the base (default:
/// %LocalAppData%\AzurLaneModManager\DesktopApp\Data, the directory MAUI's FileSystem.AppDataDirectory gives the app),
/// and the failed uploads' database ("FailedUploadsDatabasePath"), the previews created from mods' bundles
/// ("CreatedPreviewsDirectory") and the error log ("LogDirectory"), names the Api does not use, default to places inside
/// it but can be moved anywhere. MAUI's own files (the preferences, a cache) stay in MAUI's directory whatever the
/// settings say.
/// </summary>
public sealed class StorageLocations
{
    private const string FailedUploadsDatabasePathKey = "FailedUploadsDatabasePath";
    private const string FailedUploadsDatabaseFileName = "failed-uploads.db";
    private const string CreatedPreviewsDirectoryKey = "CreatedPreviewsDirectory";
    private const string CreatedPreviewsDirectoryName = "created-previews";
    private const string LogDirectoryKey = "LogDirectory";
    private const string LogDirectoryName = "logs";

    /// <summary>
    /// The SQLite file holding the failed uploads.
    /// </summary>
    public string FailedUploadsDatabasePath { get; }

    /// <summary>
    /// The directory of the previews created from mods' bundles (<see cref="CreatedPreviewStorage"/>).
    /// </summary>
    public string CreatedPreviewsDirectory { get; }

    /// <summary>
    /// The directory of the error log (<see cref="ErrorLog.ErrorLogStorage"/>), created by the log when it first writes.
    /// </summary>
    public string LogDirectory { get; }

    public StorageLocations(string failedUploadsDatabasePath, string createdPreviewsDirectory, string logDirectory)
    {
        FailedUploadsDatabasePath = failedUploadsDatabasePath;
        CreatedPreviewsDirectory = createdPreviewsDirectory;
        LogDirectory = logDirectory;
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
                settings.GetPath(CreatedPreviewsDirectoryKey, CreatedPreviewsDirectoryName),
                settings.GetPath(LogDirectoryKey, LogDirectoryName));
        }
    }
}
