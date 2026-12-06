using AzurLaneModManager.AppStorage;
using Microsoft.Extensions.Configuration;

namespace AzurLaneModManager.DesktopApp.Storage;

/// <summary>
/// Where the desktop app keeps its own files, read from the "Storage" configuration section the way the Api reads its own (<see cref="AppStorageSettings"/>).
/// Every setting is optional: "DataDirectory" is the base (default: %LocalAppData%\AzurLaneModManager\DesktopApp\Data, the directory MAUI's
///  FileSystem.AppDataDirectory gives the app), and the failed uploads' database ("FailedUploadsDatabasePath"), the previews created from mods' bundles
///  ("CreatedPreviewsDirectory"), the library cards' pictures ("CardImagesDirectory"), the error log ("LogDirectory") and the downloads of the files from Android
///  ("GameFileImportsDirectory"), names the Api does not use, default to places inside it but can be moved anywhere.
/// MAUI's own files (the preferences, a cache) stay in MAUI's directory whatever the settings say.
/// </summary>
public sealed class StorageLocations
{
    private const string FailedUploadsDatabasePathKey = "FailedUploadsDatabasePath";
    private const string FailedUploadsDatabaseFileName = "failed-uploads.db";
    private const string CreatedPreviewsDirectoryKey = "CreatedPreviewsDirectory";
    private const string CreatedPreviewsDirectoryName = "created-previews";
    private const string CardImagesDirectoryKey = "CardImagesDirectory";
    private const string CardImagesDirectoryName = "card-images";
    private const string LogDirectoryKey = "LogDirectory";
    private const string LogDirectoryName = "logs";
    private const string GameFileImportsDirectoryKey = "GameFileImportsDirectory";
    private const string GameFileImportsDirectoryName = "game-file-imports";

    /// <summary>
    /// The SQLite file holding the failed uploads.
    /// </summary>
    public string FailedUploadsDatabasePath { get; }

    /// <summary>
    /// The directory of the previews created from mods' bundles (<see cref="CreatedPreviewStorage"/>).
    /// </summary>
    public string CreatedPreviewsDirectory { get; }

    /// <summary>
    /// The directory of the pictures the library's cards show (<see cref="ApiIntegration.Images.CardImageCache"/>), created when the first is downloaded.
    /// </summary>
    public string CardImagesDirectory { get; }

    /// <summary>
    /// The directory of the error log (<see cref="ErrorLog.ErrorLogStorage"/>), created by the log when it first writes.
    /// </summary>
    public string LogDirectory { get; }

    /// <summary>
    /// The directory of the downloads of the files from Android (<see cref="GameFileImport.GameFileImportService"/>), one directory each, created with the first.
    /// </summary>
    public string GameFileImportsDirectory { get; }

    public StorageLocations(string failedUploadsDatabasePath, string createdPreviewsDirectory, string cardImagesDirectory, string logDirectory, string gameFileImportsDirectory)
    {
        FailedUploadsDatabasePath = failedUploadsDatabasePath;
        CreatedPreviewsDirectory = createdPreviewsDirectory;
        CardImagesDirectory = cardImagesDirectory;
        LogDirectory = logDirectory;
        GameFileImportsDirectory = gameFileImportsDirectory;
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
        /// The locations in <paramref name="configuration"/>, with the desktop app's own defaults (its project's company and product).
        /// </summary>
        public static StorageLocations FromConfiguration(IConfiguration configuration)
        {
            AppStorageSettings settings = new AppStorageSettings(configuration, typeof(StorageLocations).Assembly);

            return new StorageLocations(
                settings.GetPath(FailedUploadsDatabasePathKey, FailedUploadsDatabaseFileName),
                settings.GetPath(CreatedPreviewsDirectoryKey, CreatedPreviewsDirectoryName),
                settings.GetPath(CardImagesDirectoryKey, CardImagesDirectoryName),
                settings.GetPath(LogDirectoryKey, LogDirectoryName),
                settings.GetPath(GameFileImportsDirectoryKey, GameFileImportsDirectoryName));
        }
    }
}
