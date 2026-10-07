namespace AzurLaneModManager.MobileApp.Prototyping.FileScanning;

/// <summary>
/// Constants used throughout the file scanning module. The game's own paths and directory names live in Core instead
/// (<see cref="Core.AzurLaneFiles.AzurLaneGamePaths"/>, <see cref="Core.AzurLaneFiles.AzurLaneFileConstants"/>), since
/// real (non-debug) code needs those too.
/// </summary>
public static class FileScanningConstants
{
    /// <summary>
    /// Minimum file size in bytes to consider as a valid bundle file.
    /// Smaller files are likely metadata or system files, not actual bundles.
    /// Files without extensions are considered valid bundles if they meet this size requirement.
    /// </summary>
    public const long MinimumBundleSize = 1000;
}
