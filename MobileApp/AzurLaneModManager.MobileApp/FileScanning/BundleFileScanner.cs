using AzurLaneModManager.MobileApp.FileScanning.Models;

namespace AzurLaneModManager.MobileApp.FileScanning;

/// <summary>
/// Scans directories for asset bundle files and extracts metadata.
/// </summary>
public class BundleFileScanner
{
    /// <summary>
    /// Scan a directory for asset bundle files of a specific type.
    /// </summary>
    /// <param name="dir">Directory to scan</param>
    /// <param name="type">Type of bundles to look for</param>
    /// <returns>List of bundle files found</returns>
    public static List<BundleInfo> ScanDirectory(DirectoryInfo dir, BundleType type)
    {
        var bundles = new List<BundleInfo>();

        if (!dir.Exists)
            return bundles;

        try
        {
            foreach (var file in dir.GetFiles("*", SearchOption.TopDirectoryOnly))
            {
                // Skip small files (likely metadata or system files, not actual bundles)
                if (file.Length < FileScanningConstants.MinimumBundleSize)
                    continue;

                // Accept all files that meet the minimum size requirement
                // Bundle files typically don't have extensions (e.g., "tiancheng_cv_2")
                var bundleInfo = CreateBundleInfo(file, type);
                bundles.Add(bundleInfo);
            }
        }
        catch (UnauthorizedAccessException ex)
        {
            System.Diagnostics.Debug.WriteLine($"Access denied scanning {dir.FullName}: {ex.Message}");
        }

        return bundles;
    }

    /// <summary>
    /// Recursively scan a directory for asset bundle files of a specific type.
    /// </summary>
    /// <param name="dir">Directory to scan</param>
    /// <param name="type">Type of bundles to look for</param>
    /// <returns>List of bundle files found</returns>
    public static List<BundleInfo> ScanDirectoryRecursive(DirectoryInfo dir, BundleType type)
    {
        var bundles = new List<BundleInfo>();

        if (!dir.Exists)
            return bundles;

        try
        {
            // Scan current directory
            bundles.AddRange(ScanDirectory(dir, type));

            // Recursively scan subdirectories
            foreach (var subdir in dir.GetDirectories())
            {
                bundles.AddRange(ScanDirectoryRecursive(subdir, type));
            }
        }
        catch (UnauthorizedAccessException ex)
        {
            System.Diagnostics.Debug.WriteLine($"Access denied scanning {dir.FullName}: {ex.Message}");
        }

        return bundles;
    }

    /// <summary>
    /// Create a BundleInfo object from a file.
    /// </summary>
    private static BundleInfo CreateBundleInfo(FileInfo file, BundleType type)
    {
        return new BundleInfo
        {
            Id = $"{type.ToString().ToLower()}:{file.Name}",
            Name = Path.GetFileNameWithoutExtension(file.Name),
            Path = file.FullName,
            Type = type,
            FileSize = file.Length
        };
    }
}
