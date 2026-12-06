namespace AzurLaneModManager.ApiContract.LibraryStorage;

/// <summary>
/// Whether an upload fits on the mod server's disk, the same for every app that uploads: the desktop app's mods and the phone's game files.
/// A disk whose space is not known takes any upload.
/// </summary>
public sealed class UploadSpaceRule
{
    /// <summary>
    /// What an upload must leave free on the disk, so it never fills the disk to the last byte.
    /// </summary>
    public const long KeptFreeBytes = 500L * 1024 * 1024;

    /// <summary>
    /// Whether an upload of <paramref name="neededBytes"/> fits on the disk with <see cref="KeptFreeBytes"/> still free afterwards.
    /// </summary>
    public bool HasRoomFor(long neededBytes, DiskSpaceInfo diskSpace) =>
        diskSpace.FreeBytes is not long freeBytes || neededBytes + KeptFreeBytes <= freeBytes;
}
