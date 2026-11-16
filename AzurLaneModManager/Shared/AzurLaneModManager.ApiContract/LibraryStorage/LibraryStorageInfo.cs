namespace AzurLaneModManager.ApiContract.LibraryStorage;

/// <summary>
/// How much the Api's mod library takes up, and the space on its disk.
/// </summary>
public class LibraryStorageInfo
{
    /// <summary>
    /// The size of every file in the library: the mods with their previews and edits, the drafts, and what interrupted imports left behind.
    /// </summary>
    public long LibraryBytes { get; set; }

    public DiskSpaceInfo DiskSpace { get; set; } = new DiskSpaceInfo();
}
