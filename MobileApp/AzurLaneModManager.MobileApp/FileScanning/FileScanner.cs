using AzurLaneModManager.MobileApp.FileScanning.Models;

namespace AzurLaneModManager.MobileApp.FileScanning;

/// <summary>
/// Orchestrates the scanning of Azur Lane asset bundles across multiple bundle types.
/// Uses DirectoryResolver to locate game data and BundleScanner to find individual files.
/// </summary>
public class FileScanner
{
    /// <summary>
    /// Get the AssetBundles directory of the Azur Lane EN/Global client.
    /// </summary>
    public static DirectoryInfo? GetGameDataDirectory()
    {
        return GameFilesDirectoryResolver.ResolveAssetBundlesDirectory();
    }

    /// <summary>
    /// Scan the EN/Global client's AssetBundles directory for asset bundle files.
    /// </summary>
    public static async Task<ScanResult> ScanGameDataAsync()
    {
        var baseDir = GameFilesDirectoryResolver.ResolveAssetBundlesDirectory();

        if (baseDir == null)
        {
            var errorMessage = $"Game data directory not found for {FileScanningConstants.GamePackageName}.\n\n" +
                $"Checked path:\n{FileScanningConstants.AssetBundlesPath}\n\n" +
                $"Please ensure:\n" +
                $"• The game is installed and has been launched at least once\n" +
                $"• You have granted file access permissions\n" +
                $"• Game resources have been downloaded";

            return new ScanResult { Success = false, ErrorMessage = errorMessage };
        }

        var allBundles = new List<BundleInfo>();

        // Scan live2d/
        var l2dCharDir = new DirectoryInfo(Path.Combine(baseDir.FullName, FileScanningConstants.BundleDirectories.Live2d, "char"));
        if (l2dCharDir.Exists)
        {
            allBundles.AddRange(BundleFileScanner.ScanDirectory(l2dCharDir, BundleType.Live2d));
        }

        // Fallback: scan whole live2d/ recursively
        if (allBundles.Count == 0)
        {
            var l2dDir = new DirectoryInfo(Path.Combine(baseDir.FullName, FileScanningConstants.BundleDirectories.Live2d));
            if (l2dDir.Exists)
            {
                allBundles.AddRange(BundleFileScanner.ScanDirectoryRecursive(l2dDir, BundleType.Live2d));
            }
        }

        // Scan painting/
        var paintingDir = new DirectoryInfo(Path.Combine(baseDir.FullName, FileScanningConstants.BundleDirectories.Painting));
        if (paintingDir.Exists)
        {
            allBundles.AddRange(BundleFileScanner.ScanDirectory(paintingDir, BundleType.Painting));
        }

        // Scan spine/
        var spineDir = new DirectoryInfo(Path.Combine(baseDir.FullName, FileScanningConstants.BundleDirectories.SpinePainting));
        if (spineDir.Exists)
        {
            allBundles.AddRange(BundleFileScanner.ScanDirectory(spineDir, BundleType.SpinePainting));
        }

        if (allBundles.Count == 0)
        {
            return new ScanResult
            {
                Success = false,
                ErrorMessage = $"No bundle files found in {baseDir.FullName}"
            };
        }

        return await Task.FromResult(new ScanResult { Success = true, Bundles = allBundles });
    }
}
