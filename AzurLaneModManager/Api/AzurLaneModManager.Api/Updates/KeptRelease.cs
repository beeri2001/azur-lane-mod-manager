using AzurLaneModManager.ApiContract.Updates;

namespace AzurLaneModManager.Api.Updates;

/// <summary>
/// The latest release GitHub gave, as the Api keeps it (<see cref="KeptReleaseStore"/>) to offer it while GitHub cannot be reached: the release, its files, when GitHub
///  last gave it, and how the builds GitHub compared with it compare.
/// </summary>
public sealed class KeptRelease
{
    public ReleaseInfo Info { get; }

    /// <summary>
    /// The release's files by their kind (<see cref="ReleaseFileKinds"/>), as <see cref="GitHubRelease.Files"/>.
    /// </summary>
    public IReadOnlyDictionary<string, GitHubReleaseFile> Files { get; }

    /// <summary>
    /// When GitHub last gave the release.
    /// </summary>
    public DateTimeOffset FoundAt { get; }

    /// <summary>
    /// How each build GitHub compared with the release compares, by the build's commit in lowercase.
    /// </summary>
    public IReadOnlyDictionary<string, BuildFreshness> Comparisons { get; }

    public KeptRelease(ReleaseInfo info, IReadOnlyDictionary<string, GitHubReleaseFile> files, DateTimeOffset foundAt, IReadOnlyDictionary<string, BuildFreshness> comparisons)
    {
        Info = info;
        Files = files;
        FoundAt = foundAt;
        Comparisons = comparisons;
    }

    /// <summary>
    /// This release with how the build of <paramref name="buildCommit"/> (in lowercase) compares with it.
    /// </summary>
    public KeptRelease WithComparison(string buildCommit, BuildFreshness freshness) =>
        new KeptRelease(Info, Files, FoundAt, new Dictionary<string, BuildFreshness>(Comparisons) { [buildCommit] = freshness });
}
