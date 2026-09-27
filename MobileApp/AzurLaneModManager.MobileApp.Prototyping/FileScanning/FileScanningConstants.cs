namespace AzurLaneModManager.MobileApp.Prototyping.FileScanning;

/// <summary>
/// Constants used throughout the file scanning module. The game's own paths live in
/// <see cref="Core.AzurLaneFiles.AzurLaneGamePaths"/> instead, since real (non-debug) code needs those too.
/// </summary>
public static class FileScanningConstants
{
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
