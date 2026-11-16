using AzurLaneModManager.ApiContract.Updates;

namespace AzurLaneModManager.Api.FetchableResources;

/// <summary>
/// Puts together what the Api answers about the fetchable resources (<see cref="FetchableResourceVersions"/>): the version each holds, and how its last fetch ended.
/// </summary>
public sealed class FetchableResourceVersionsReader
{
    private static readonly IReadOnlyDictionary<FetchableResourceOutcome, FetchableResourceFetchOutcome> SentOutcomes = new Dictionary<FetchableResourceOutcome, FetchableResourceFetchOutcome>
    {
        [FetchableResourceOutcome.Updated] = FetchableResourceFetchOutcome.Updated,
        [FetchableResourceOutcome.AlreadyCurrent] = FetchableResourceFetchOutcome.AlreadyCurrent,
        [FetchableResourceOutcome.Unreachable] = FetchableResourceFetchOutcome.Unreachable,
        [FetchableResourceOutcome.NotValid] = FetchableResourceFetchOutcome.NotValid,
        [FetchableResourceOutcome.TooNew] = FetchableResourceFetchOutcome.TooNew,
        [FetchableResourceOutcome.Failed] = FetchableResourceFetchOutcome.Failed
    };

    private readonly IReadOnlyList<IFetchableResource> _resources;
    private readonly FetchableResourceFetchService _fetchService;

    public FetchableResourceVersionsReader(IEnumerable<IFetchableResource> resources, FetchableResourceFetchService fetchService)
    {
        _fetchService = fetchService;

        _resources = resources.ToList();
    }

    public async Task<FetchableResourceVersions> ReadAsync(CancellationToken cancellationToken)
    {
        Dictionary<string, string> versions = [];
        Dictionary<string, FetchableResourceFetch> lastFetches = [];
        foreach (IFetchableResource resource in _resources)
        {
            versions[resource.FileName] = await resource.GetVersionAsync(cancellationToken);

            LastFetch? lastFetch = _fetchService.GetLastFetch(resource.FileName);
            if (lastFetch is not null)
                lastFetches[resource.FileName] = new FetchableResourceFetch { Outcome = SentOutcomes[lastFetch.Outcome], FetchedAt = lastFetch.FetchedAt };
        }

        return new FetchableResourceVersions { Versions = versions, LastFetches = lastFetches };
    }
}
