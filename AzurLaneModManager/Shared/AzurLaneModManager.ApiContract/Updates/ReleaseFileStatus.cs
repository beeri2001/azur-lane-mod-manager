namespace AzurLaneModManager.ApiContract.Updates;

/// <summary>
/// One file of the latest release as the Api offers it (<see cref="Requests.Versions.GetReleaseFileRequest"/>): its size, its digest, and whether it is ready.
/// Part of what stays the same in every version: only add to it, never rename or remove.
/// </summary>
public sealed class ReleaseFileStatus
{
    public ReleaseFileState State { get; set; }

    /// <summary>
    /// The file's size in bytes.
    /// </summary>
    public long Size { get; set; }

    /// <summary>
    /// The file's SHA-256 digest, as 64 lowercase hexadecimal digits: an app checks the file it received against it.
    /// </summary>
    public string Sha256 { get; set; } = "";
}
