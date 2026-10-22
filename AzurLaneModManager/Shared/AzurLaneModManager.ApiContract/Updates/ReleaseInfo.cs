namespace AzurLaneModManager.ApiContract.Updates;

/// <summary>
/// One release of the suite on GitHub.
/// </summary>
public sealed class ReleaseInfo
{
    /// <summary>
    /// The release's tag, for example "v1.2".
    /// </summary>
    public string Tag { get; set; } = string.Empty;

    /// <summary>
    /// The release's title; its tag when it has none.
    /// </summary>
    public string Name { get; set; } = string.Empty;

    /// <summary>
    /// The commit the tag points at: the build commit of the release's programs.
    /// </summary>
    public string Commit { get; set; } = string.Empty;

    /// <summary>
    /// The release's page on GitHub.
    /// </summary>
    public string PageUrl { get; set; } = string.Empty;

    public DateTimeOffset? PublishedAt { get; set; }
}
