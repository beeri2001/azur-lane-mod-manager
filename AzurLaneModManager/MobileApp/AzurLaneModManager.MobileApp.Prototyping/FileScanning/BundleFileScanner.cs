using AzurLaneModManager.Core.AzurLaneFiles;
using AzurLaneModManager.Core.AzurLaneFiles.Exceptions;
using AzurLaneModManager.MobileApp.Prototyping.FileScanning.Models;

namespace AzurLaneModManager.MobileApp.Prototyping.FileScanning;

/// <summary>
/// Scans directories for asset bundle files and extracts metadata.
/// </summary>
public class BundleFileScanner
{
    /// <summary>
    /// Scan a directory for asset bundle files of a specific type.
    /// A directory that does not exist has no bundles.
    /// </summary>
    /// <param name="fileReader">Reader used to list the directory</param>
    /// <param name="directoryPath">Directory to scan</param>
    /// <param name="type">Type of bundles to look for</param>
    /// <param name="cancellationToken">Cancels the scan</param>
    /// <returns>List of bundle files found</returns>
    public static async Task<List<BundleInfo>> ScanDirectoryAsync(IAzurLaneFileReader fileReader, string directoryPath, BundleType type, CancellationToken cancellationToken = default)
    {
        List<BundleInfo> bundles = new();

        IReadOnlyList<AzurLaneFileEntry> entries;
        try
        {
            entries = await fileReader.ListAsync(directoryPath, cancellationToken);
        }
        catch (AzurLaneFileNotFoundException)
        {
            return bundles;
        }

        foreach (AzurLaneFileEntry entry in entries)
        {
            if (entry.IsDirectory)
                continue;

            // Skip small files (likely metadata or system files, not actual bundles)
            if (entry.Length < FileScanningConstants.MinimumBundleSize)
                continue;

            // Accept all files that meet the minimum size requirement
            // Bundle files typically don't have extensions (e.g., "tiancheng_cv_2")
            bundles.Add(CreateBundleInfo(entry, type));
        }

        return bundles;
    }

    /// <summary>
    /// Create a <see cref="BundleInfo"/> from a listed file.
    /// </summary>
    private static BundleInfo CreateBundleInfo(AzurLaneFileEntry entry, BundleType type)
    {
        return new BundleInfo
        {
            Id = $"{type.ToString().ToLower()}:{entry.Name}",
            Name = Path.GetFileNameWithoutExtension(entry.Name),
            Path = entry.FullPath,
            Type = type,
            FileSize = entry.Length
        };
    }
}
