namespace AzurLaneModManager.Api.Updates;

/// <summary>
/// One file of a release on GitHub, as the release's file list names it and GitHub offers it.
/// </summary>
public sealed class GitHubReleaseFile
{
    public string Name { get; }

    /// <summary>
    /// The file's size in bytes.
    /// </summary>
    public long Size { get; }

    /// <summary>
    /// Where GitHub offers the file, over HTTPS; GitHub redirects it to its download host.
    /// </summary>
    public Uri DownloadAddress { get; }

    /// <summary>
    /// The SHA-256 digest the release's file list gives for the file (the same as GitHub's, when GitHub gives one), as 64 lowercase hexadecimal digits.
    /// </summary>
    public string Sha256 { get; }

    public GitHubReleaseFile(string name, long size, Uri downloadAddress, string sha256)
    {
        Name = name;
        Size = size;
        DownloadAddress = downloadAddress;
        Sha256 = sha256;
    }
}
