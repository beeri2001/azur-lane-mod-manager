namespace AzurLaneModManager.ApiContract.Updates;

/// <summary>
/// The mod server's last fetch of one fetchable resource (<see cref="FetchableResourceVersions.LastFetches"/>).
/// </summary>
public sealed class FetchableResourceFetch
{
    public FetchableResourceFetchOutcome Outcome { get; set; }

    /// <summary>
    /// When the fetch ended.
    /// </summary>
    public DateTimeOffset FetchedAt { get; set; }
}
