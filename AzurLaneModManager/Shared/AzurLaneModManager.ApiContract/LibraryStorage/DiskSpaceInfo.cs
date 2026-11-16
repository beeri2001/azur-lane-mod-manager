namespace AzurLaneModManager.ApiContract.LibraryStorage;

/// <summary>
/// The space on the disk that holds the Api's mod library, as the Api reports it.
/// Both are null when the Api cannot tell (a library on a network share, on Windows).
/// </summary>
public class DiskSpaceInfo
{
    public long? FreeBytes { get; set; }

    public long? TotalBytes { get; set; }
}
