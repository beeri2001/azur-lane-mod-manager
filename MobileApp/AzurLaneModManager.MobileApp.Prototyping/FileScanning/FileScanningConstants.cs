using AzurLaneModManager.Core.AzurLaneFiles;

namespace AzurLaneModManager.MobileApp.Prototyping.FileScanning;

/// <summary>
/// Constants used throughout the file scanning module.
/// </summary>
public static class FileScanningConstants
{
    /// <summary>
    /// Package name of the Azur Lane EN/Global client (the only client supported).
    /// </summary>
    public const string GamePackageName = AzurLaneGame.PackageName;

    /// <summary>
    /// Primary external storage root. /sdcard, /mnt/sdcard and /storage/self/primary are aliases of this path.
    /// </summary>
    public const string StorageRoot = "/storage/emulated/0";

    /// <summary>
    /// Base path pattern for app data on Android.
    /// </summary>
    public const string AndroidDataPath = "Android/data";

    /// <summary>
    /// Subdirectory name for app files.
    /// </summary>
    public const string FilesSubdirectory = "files";

    /// <summary>
    /// Asset bundles directory name.
    /// </summary>
    public const string AssetBundlesDirectory = "AssetBundles";

    /// <summary>
    /// Package directory of the game: /storage/emulated/0/Android/data/com.YoStarEN.AzurLane
    /// </summary>
    public const string GamePackagePath = $"{StorageRoot}/{AndroidDataPath}/{GamePackageName}";

    /// <summary>
    /// The game's files directory: .../com.YoStarEN.AzurLane/files
    /// </summary>
    public const string GameFilesPath = $"{GamePackagePath}/{FilesSubdirectory}";

    /// <summary>
    /// The game's AssetBundles directory: .../com.YoStarEN.AzurLane/files/AssetBundles
    /// </summary>
    public const string AssetBundlesPath = $"{GameFilesPath}/{AssetBundlesDirectory}";

    /// <summary>
    /// Bundle type directory paths within AssetBundles.
    /// </summary>
    public static class BundleDirectories
    {
        /// <summary>Live2D animation models directory.</summary>
        public const string Live2d = "live2d";

        /// <summary>Static artwork/painting directory.</summary>
        public const string Painting = "painting";

        /// <summary>Dynamic Spine animation directory.</summary>
        public const string SpinePainting = "spinepainting";

        /// <summary>Shipyard icon directory.</summary>
        public const string ShipyardIcon = "shipyardicon";
    }

    /// <summary>
    /// Minimum file size in bytes to consider as a valid bundle file.
    /// Smaller files are likely metadata or system files, not actual bundles.
    /// Files without extensions are considered valid bundles if they meet this size requirement.
    /// </summary>
    public const long MinimumBundleSize = 1000;
}
