namespace AzurLaneModManager.ApiContract.Updates;

/// <summary>
/// The Api's answer to a <see cref="Requests.Versions.GetLatestVersionRequest"/>: the suite's latest release on GitHub, whether the Api's build and the build
///  that asked are behind it, and which fetched files the Api's build cannot read.
/// Part of what stays the same in every version (with the identity request), so an app can ask an Api of another version too: only add to it, never rename or remove.
/// </summary>
public sealed class LatestVersion
{
    public ReleaseLookup Lookup { get; set; }

    /// <summary>
    /// The latest release, when <see cref="Lookup"/> is <see cref="ReleaseLookup.Found"/>.
    /// </summary>
    public ReleaseInfo? Release { get; set; }

    /// <summary>
    /// When GitHub last gave <see cref="Release"/>, when GitHub cannot be reached now and the release is the one the Api kept; null when GitHub gave it just now.
    /// </summary>
    public DateTimeOffset? KeptReleaseFoundAt { get; set; }

    /// <summary>
    /// The files of <see cref="Release"/> the Api offers, by their kind (<see cref="ReleaseFileKinds"/>); empty when there is no release or it has no usable files.
    /// </summary>
    public IReadOnlyDictionary<string, ReleaseFileStatus> Files { get; set; } = new Dictionary<string, ReleaseFileStatus>();

    /// <summary>
    /// How the Api's own build compares with the release.
    /// </summary>
    public BuildFreshness ApiBuild { get; set; }

    /// <summary>
    /// How the build the request named compares with the release; null when it named none.
    /// </summary>
    public BuildFreshness? AskedBuild { get; set; }

    /// <summary>
    /// The fetchable resources (<see cref="FetchableResourceNames"/>) whose newest file is of a newer format than the Api's build reads, so the Api keeps an older copy;
    ///  empty when it reads them all.
    /// </summary>
    public IReadOnlyList<string> TooNewResources { get; set; } = [];
}
