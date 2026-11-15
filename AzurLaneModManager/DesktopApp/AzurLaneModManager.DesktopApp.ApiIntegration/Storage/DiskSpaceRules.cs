using AzurLaneModManager.ApiContract.LibraryStorage;

namespace AzurLaneModManager.DesktopApp.ApiIntegration.Storage;

/// <summary>
/// What the space on the mod server's disk means for the user: when it is almost full.
/// A disk whose space is not known never counts as full.
/// </summary>
public sealed class DiskSpaceRules
{
    private const long AlmostFullBytes = 5L * 1024 * 1024 * 1024;
    private const double AlmostFullShare = 0.1;

    /// <summary>
    /// Whether the disk is almost full: less than 5 GB free, or less than a tenth of it.
    /// </summary>
    public bool IsAlmostFull(DiskSpaceInfo diskSpace)
    {
        if (diskSpace is not { FreeBytes: long freeBytes, TotalBytes: long totalBytes })
            return false;

        return freeBytes < AlmostFullBytes || freeBytes < totalBytes * AlmostFullShare;
    }
}
