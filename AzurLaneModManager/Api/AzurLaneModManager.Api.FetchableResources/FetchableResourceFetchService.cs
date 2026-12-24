using Microsoft.Extensions.Logging;

namespace AzurLaneModManager.Api.FetchableResources;

/// <summary>
/// Fetches every <see cref="IFetchableResource"/>, for <see cref="FetchableResourceRefresher"/> and when the user asks, or only the outdated ones, for an app that
///  is about to use them, one round at a time.
/// Keeps how each resource's last fetch ended, in memory (the first round runs when the Api starts), and records which were too new in
///  <see cref="TooNewResourceService"/>.
/// </summary>
public sealed class FetchableResourceFetchService : IDisposable
{
    /// <summary>
    /// How long a fetched resource counts as the newest one: as long as GitHub may answer with the same copy from its cache, so fetching it sooner gains nothing.
    /// </summary>
    public static readonly TimeSpan RecentFetchAge = TimeSpan.FromMinutes(5);

    private static readonly IReadOnlySet<FetchableResourceOutcome> TakenInOutcomes = new HashSet<FetchableResourceOutcome>
    {
        FetchableResourceOutcome.Updated,
        FetchableResourceOutcome.AlreadyCurrent
    };

    private readonly IReadOnlyList<IFetchableResource> _resources;
    private readonly GitHubFetchableResourceClient _client;
    private readonly TooNewResourceService _tooNewResourceService;
    private readonly TimeProvider _timeProvider;
    private readonly ILogger<FetchableResourceFetchService> _logger;
    // A round asked for while another runs waits for it, then fetches again, so it never answers with a round that started before it was asked.
    private readonly SemaphoreSlim _roundLock = new SemaphoreSlim(1, 1);
    private readonly Lock _lastFetchesLock = new Lock();
    private readonly Dictionary<string, LastFetch> _lastFetches = new Dictionary<string, LastFetch>(StringComparer.Ordinal);

    public FetchableResourceFetchService(IEnumerable<IFetchableResource> resources, GitHubFetchableResourceClient client, TooNewResourceService tooNewResourceService, TimeProvider timeProvider, ILogger<FetchableResourceFetchService> logger)
    {
        _client = client;
        _tooNewResourceService = tooNewResourceService;
        _timeProvider = timeProvider;
        _logger = logger;

        _resources = resources.ToList();
    }

    /// <summary>
    /// Fetch every resource, after the round that runs already, if any.
    /// A resource that fails is recorded as <see cref="FetchableResourceOutcome.Failed"/>, and the others are still fetched.
    /// </summary>
    /// <exception cref="OperationCanceledException"><paramref name="cancellationToken"/> was cancelled.</exception>
    public async Task FetchAllAsync(CancellationToken cancellationToken)
    {
        await _roundLock.WaitAsync(cancellationToken);
        try
        {
            foreach (IFetchableResource resource in _resources)
                await FetchAsync(resource, cancellationToken);
        }
        finally
        {
            _roundLock.Release();
        }
    }

    /// <summary>
    /// Fetch every resource whose newest copy was not taken in within <see cref="RecentFetchAge"/>, after the round that runs already, if any.
    /// A resource that round fetched is recent by then, and is not fetched again.
    /// </summary>
    /// <exception cref="OperationCanceledException"><paramref name="cancellationToken"/> was cancelled.</exception>
    public async Task FetchOutdatedAsync(CancellationToken cancellationToken)
    {
        await _roundLock.WaitAsync(cancellationToken);
        try
        {
            foreach (IFetchableResource resource in _resources)
            {
                if (IsOutdated(resource))
                    await FetchAsync(resource, cancellationToken);
            }
        }
        finally
        {
            _roundLock.Release();
        }
    }

    /// <summary>
    /// How the last fetch of the resource with <paramref name="fileName"/> ended; null when it was not fetched since the Api started.
    /// </summary>
    public LastFetch? GetLastFetch(string fileName)
    {
        lock (_lastFetchesLock)
            return _lastFetches.GetValueOrDefault(fileName);
    }

    public void Dispose() =>
        _roundLock.Dispose();

    private bool IsOutdated(IFetchableResource resource)
    {
        LastFetch? lastFetch = GetLastFetch(resource.FileName);
        if (lastFetch is null || !TakenInOutcomes.Contains(lastFetch.Outcome))
            return true;

        // The distance either way: a clock that was set back since (a Raspberry Pi has none of its own) puts the fetch in the future.
        TimeSpan distance = (_timeProvider.GetUtcNow() - lastFetch.FetchedAt).Duration();

        return distance >= RecentFetchAge;
    }

    // A failure (such as a resource's database being unusable) is logged and tried again next time; it must neither stop the Api nor keep the other resources from
    //  being fetched.
    private async Task FetchAsync(IFetchableResource resource, CancellationToken cancellationToken)
    {
        FetchableResourceOutcome outcome;
        try
        {
            outcome = await _client.FetchAsync(resource, cancellationToken);
            _tooNewResourceService.Record(resource.FileName, outcome);
            _logger.LogInformation("Fetchable resource {FileName}: {Outcome}.", resource.FileName, outcome);
        }
        catch (Exception exception) when (exception is not OperationCanceledException)
        {
            outcome = FetchableResourceOutcome.Failed;
            _logger.LogError(exception, "Fetching the resource {FileName} failed.", resource.FileName);
        }

        LastFetch lastFetch = new LastFetch(outcome, _timeProvider.GetUtcNow());
        lock (_lastFetchesLock)
            _lastFetches[resource.FileName] = lastFetch;
    }
}
