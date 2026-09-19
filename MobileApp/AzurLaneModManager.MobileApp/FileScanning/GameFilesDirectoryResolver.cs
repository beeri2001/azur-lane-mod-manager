namespace AzurLaneModManager.MobileApp.FileScanning;

/// <summary>
/// Resolves the location of the AssetBundles directory for the Azur Lane EN/Global client.
/// </summary>
public class GameFilesDirectoryResolver
{
    /// <summary>
    /// Attempt to resolve the AssetBundles directory of the EN/Global client:
    /// /storage/emulated/0/Android/data/com.YoStarEN.AzurLane/files/AssetBundles
    /// First verifies that the package directory itself is accessible before drilling down to AssetBundles.
    /// </summary>
    /// <returns>The AssetBundles directory if found and accessible; otherwise null</returns>
    public static DirectoryInfo? ResolveAssetBundlesDirectory()
    {
        DirectoryAccessStatus packageStatus = PermissionHelper.GetPermissionStatus(FileScanningConstants.GamePackagePath);
        System.Diagnostics.Debug.WriteLine($"[GameFilesDirectoryResolver] Package directory status for {FileScanningConstants.GamePackageName}: {packageStatus}");

        if (packageStatus != DirectoryAccessStatus.Accessible)
            return null;

        DirectoryInfo assetBundlesDirectory = new DirectoryInfo(FileScanningConstants.AssetBundlesPath);

        if (assetBundlesDirectory.Exists && PermissionHelper.CanAccessDirectory(assetBundlesDirectory.FullName))
        {
            System.Diagnostics.Debug.WriteLine($"[GameFilesDirectoryResolver] Found AssetBundles at: {assetBundlesDirectory.FullName}");
            return assetBundlesDirectory;
        }

        if (assetBundlesDirectory.Exists)
        {
            System.Diagnostics.Debug.WriteLine($"[GameFilesDirectoryResolver] AssetBundles directory exists but permission denied: {assetBundlesDirectory.FullName}");
        }
        else
        {
            System.Diagnostics.Debug.WriteLine($"[GameFilesDirectoryResolver] AssetBundles directory not found: {assetBundlesDirectory.FullName}");
        }

        return null;
    }
}
