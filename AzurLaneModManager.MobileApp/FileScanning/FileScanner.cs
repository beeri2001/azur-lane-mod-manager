using AzurLaneModManager.MobileApp.FileScanning.Models;

namespace AzurLaneModManager.MobileApp.FileScanning;

/// <summary>
/// Orchestrates the scanning of Azur Lane asset bundles across multiple bundle types.
/// Uses DirectoryResolver to locate game data and BundleScanner to find individual files.
/// </summary>
public class FileScanner
{
    /// <summary>
    /// Detect which Azur Lane game versions are installed.
    /// </summary>
    public static async Task<List<string>> DetectInstalledGameVersionsAsync()
    {
        var installedGames = new List<string>();

        foreach (var (packageName, _) in FileScanningConstants.GamePackages)
        {
            if (GameFilesDirectoryResolver.ResolveAssetBundlesDirectory(packageName) != null)
            {
                installedGames.Add(packageName);
            }
        }

        return await Task.FromResult(installedGames);
    }

    /// <summary>
    /// Get display label for a package name.
    /// </summary>
    public static string GetDisplayName(string packageName)
    {
        var gamePackage = FileScanningConstants.GamePackages.FirstOrDefault(g => g.PackageName == packageName);
        return gamePackage.Label ?? packageName;
    }

    /// <summary>
    /// Get all known game packages (regardless of whether they're installed).
    /// </summary>
    public static List<string> GetAllKnownPackages()
    {
        return FileScanningConstants.GamePackages.Select(g => g.PackageName).ToList();
    }

    /// <summary>
    /// Get the AssetBundles directory for a specific game package.
    /// </summary>
    public static DirectoryInfo? GetGameDataDirectory(string packageName)
    {
        return GameFilesDirectoryResolver.ResolveAssetBundlesDirectory(packageName);
    }

    /// <summary>
    /// Scan a game package's AssetBundles directory for asset bundle files.
    /// </summary>
    public static async Task<ScanResult> ScanGameDataAsync(string packageName)
    {
        var baseDir = GameFilesDirectoryResolver.ResolveAssetBundlesDirectory(packageName);

        if (baseDir == null)
        {
            var checkedPaths = GameFilesDirectoryResolver.GetCheckedPaths(packageName);
            var errorMessage = $"Game data directory not found for {packageName}.\n\n" +
                $"Checked paths:\n{string.Join("\n", checkedPaths)}\n\n" +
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
