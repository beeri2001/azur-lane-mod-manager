namespace AzurLaneModManager.Api.Updates;

/// <summary>
/// A file of the latest release that the Api downloaded and checked, ready to give the apps.
/// </summary>
public sealed class ReadyReleaseFile
{
    /// <summary>
    /// Where the file is.
    /// </summary>
    public string Path { get; }

    /// <summary>
    /// The file as the release lists it.
    /// </summary>
    public GitHubReleaseFile File { get; }

    public ReadyReleaseFile(string path, GitHubReleaseFile file)
    {
        Path = path;
        File = file;
    }
}
