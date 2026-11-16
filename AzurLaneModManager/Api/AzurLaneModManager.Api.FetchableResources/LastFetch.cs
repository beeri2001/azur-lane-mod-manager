namespace AzurLaneModManager.Api.FetchableResources;

/// <summary>
/// How the last fetch of a resource ended, and when (<see cref="FetchableResourceFetchService.GetLastFetch"/>).
/// </summary>
public sealed class LastFetch
{
    public FetchableResourceOutcome Outcome { get; }

    public DateTimeOffset FetchedAt { get; }

    public LastFetch(FetchableResourceOutcome outcome, DateTimeOffset fetchedAt)
    {
        Outcome = outcome;
        FetchedAt = fetchedAt;
    }
}
