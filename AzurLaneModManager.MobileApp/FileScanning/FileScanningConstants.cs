namespace AzurLaneModManager.MobileApp.FileScanning;

/// <summary>
/// Constants used throughout the file scanning module.
/// </summary>
public static class FileScanningConstants
{
    /// <summary>
    /// Known Azur Lane game packages by region.
    /// </summary>
    public static readonly List<(string PackageName, string Label)> GamePackages = new()
    {
        ("com.YoStarEN.AzurLane", "YoStar EN"),
        ("com.YoStarJP.AzurLane", "YoStar JP"),
        ("com.YoStarKR.AzurLane", "YoStar KR"),
        ("com.bilibili.azurlane", "Bilibili CN"),
        ("com.hkmanju.azurlane.alig", "Manjuu ALIG"),
        ("com.hkmanju.azurlane.gp", "Manjuu GP"),
    };

    /// <summary>
    /// Possible external storage root paths, ordered by likelihood.
    /// </summary>
    public static readonly List<string> StorageRoots = new()
    {
        "/storage/emulated/0",
        "/sdcard",
        "/mnt/sdcard"
    };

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
