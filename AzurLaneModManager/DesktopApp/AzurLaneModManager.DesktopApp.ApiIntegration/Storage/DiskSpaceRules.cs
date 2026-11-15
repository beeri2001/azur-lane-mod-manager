using AzurLaneModManager.ApiContract.LibraryStorage;

namespace AzurLaneModManager.DesktopApp.ApiIntegration.Storage;

/// <summary>
/// What the space on the mod server's disk means for the user: when it is almost full, and whether an upload fits.
/// A disk whose space is not known never counts as full, and takes any upload.
/// </summary>
public sealed class DiskSpaceRules
{
    /// <summary>
    /// What an upload must leave free on the disk, so it never fills the disk to the last byte.
    /// </summary>
    public const long KeptFreeBytes = 500L * 1024 * 1024;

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

    /// <summary>
    /// Whether an upload of <paramref name="neededBytes"/> fits on the disk with <see cref="KeptFreeBytes"/> still free afterwards.
    /// </summary>
    public bool HasRoomFor(long neededBytes, DiskSpaceInfo diskSpace) =>
        diskSpace.FreeBytes is not long freeBytes || neededBytes + KeptFreeBytes <= freeBytes;
}
