namespace AzurLaneModManager.MobileApp.FileScanning;

/// <summary>
/// Resolves the location of the AssetBundles directory for Azur Lane game installations.
/// Handles finding directories across multiple storage roots and path variations.
/// </summary>
public class GameFilesDirectoryResolver
{
    /// <summary>
    /// Attempt to resolve the AssetBundles directory for a given game package.
    /// Checks multiple storage roots and path variations.
    /// First verifies that the package directory itself is accessible before drilling down to AssetBundles.
    /// </summary>
    /// <param name="packageName">The Android package name (e.g., "com.YoStarEN.AzurLane")</param>
    /// <returns>The AssetBundles directory if found; otherwise null</returns>
    public static DirectoryInfo? ResolveAssetBundlesDirectory(string packageName)
    {
        IReadOnlyList<string> storageRoots = FileScanningConstants.StorageRoots;

        // Primary path: /storage/emulated/0/Android/data/{package}/files/AssetBundles
        foreach (string root in storageRoots)
        {
            DirectoryInfo packageDirctory = new DirectoryInfo(Path.Combine(root, FileScanningConstants.AndroidDataPath, packageName));

            // First, check if the package directory itself is accessible
            DirectoryAccessStatus packageStatus = PermissionHelper.GetPermissionStatus(packageDirctory.FullName);
            System.Diagnostics.Debug.WriteLine($"[GameFilesDirectoryResolver] Package directory status for {packageName}: {packageStatus}");

            if (packageStatus != DirectoryAccessStatus.Accessible)
                continue;

            // Now try the primary path with /files/AssetBundles
            DirectoryInfo assetBundlesDirectory = new DirectoryInfo(Path.Combine(packageDirctory.FullName, FileScanningConstants.FilesSubdirectory, FileScanningConstants.AssetBundlesDirectory));

            if (assetBundlesDirectory.Exists && PermissionHelper.CanAccessDirectory(assetBundlesDirectory.FullName))
            {
                System.Diagnostics.Debug.WriteLine($"[GameFilesDirectoryResolver] Found AssetBundles at: {assetBundlesDirectory.FullName}");
                return assetBundlesDirectory;
            }
            else if (assetBundlesDirectory.Exists)
            {
                System.Diagnostics.Debug.WriteLine($"[GameFilesDirectoryResolver] AssetBundles directory exists but permission denied: {assetBundlesDirectory.FullName}");
            }

            // Fallback: try without files/ prefix (some clients differ)
            string altPath = Path.Combine(assetBundlesDirectory.FullName, FileScanningConstants.AssetBundlesDirectory);
            DirectoryInfo altDir = new DirectoryInfo(altPath);

            if (altDir.Exists && PermissionHelper.CanAccessDirectory(altPath))
            {
                System.Diagnostics.Debug.WriteLine($"[GameFilesDirectoryResolver] Found AssetBundles (alt path) at: {altPath}");
                return altDir;
            }
            else if (altDir.Exists)
            {
                System.Diagnostics.Debug.WriteLine($"[GameFilesDirectoryResolver] AssetBundles directory exists but permission denied (alt path): {altPath}");
            }
        }

        System.Diagnostics.Debug.WriteLine($"[GameFilesDirectoryResolver] AssetBundles directory not found for {packageName}");
        return null;
    }

    /// <summary>
    /// Get all directory paths that were checked when attempting to resolve the AssetBundles directory.
    /// Useful for diagnostic and error reporting.
    /// </summary>
    /// <param name="packageName">The Android package name</param>
    /// <returns>List of paths that were checked</returns>
    public static List<string> GetCheckedPaths(string packageName)
    {
        List<string> paths = new List<string>();
        IReadOnlyList<string> storageRoots = FileScanningConstants.StorageRoots;

        foreach (string root in storageRoots)
        {
            paths.Add(Path.Combine(root, FileScanningConstants.AndroidDataPath, packageName, FileScanningConstants.FilesSubdirectory, FileScanningConstants.AssetBundlesDirectory));
            paths.Add(Path.Combine(root, FileScanningConstants.AndroidDataPath, packageName, FileScanningConstants.AssetBundlesDirectory));
        }

        return paths;
    }
}
