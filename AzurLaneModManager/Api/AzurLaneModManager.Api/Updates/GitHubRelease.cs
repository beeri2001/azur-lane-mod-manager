using AzurLaneModManager.ApiContract.Updates;

namespace AzurLaneModManager.Api.Updates;

/// <summary>
/// The latest release as GitHub gave it: what the apps are told about it, and the files the mod server can download from it.
/// </summary>
public sealed class GitHubRelease
{
    public ReleaseInfo Info { get; }

    /// <summary>
    /// The release's files by their kind (<see cref="ReleaseFileKinds"/>); a kind the release has no usable file of is left out.
    /// </summary>
    public IReadOnlyDictionary<string, GitHubReleaseFile> Files { get; }

    public GitHubRelease(ReleaseInfo info, IReadOnlyDictionary<string, GitHubReleaseFile> files)
    {
        Info = info;
        Files = files;
    }
}
