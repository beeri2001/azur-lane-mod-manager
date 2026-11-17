using System.Collections.Concurrent;
using System.Text.Json;
using AzurLaneModManager.Api.FetchableResources;
using AzurLaneModManager.ApiContract;
using AzurLaneModManager.ApiContract.Updates;

namespace AzurLaneModManager.Api.Updates;

/// <summary>
/// The suite's latest release, as the Api tells the apps (<see cref="LatestVersion"/>) with the fetchable resources that were too new for it: the Api is the only part
///  of the suite that asks GitHub.
/// The release is kept for <see cref="UpdateSettings.CheckInterval"/> (an answer GitHub could not give, for <see cref="UpdateSettings.FailedCheckRetryInterval"/>),
///  and how a commit compares with a release for as long as the Api runs, since that never changes (a comparison GitHub did not give is asked again).
/// Nothing is checked while nobody asks.
/// </summary>
public sealed class LatestVersionService
{
    // A git commit in hexadecimal, shortened or full: anything else is never sent on to GitHub.
    private const int ShortestCommitLength = 7;
    private const int LongestCommitLength = 64;

    private readonly GitHubReleaseClient _gitHubReleaseClient;
    private readonly UpdateSettings _settings;
    private readonly AppBuild _appBuild;
    private readonly TooNewResourceService _tooNewResourceService;
    private readonly TimeProvider _timeProvider;
    private readonly ILogger<LatestVersionService> _logger;
    // One look at GitHub at a time; the requests meanwhile wait for its answer.
    private readonly SemaphoreSlim _lookupLock = new SemaphoreSlim(1, 1);
    private readonly ConcurrentDictionary<(string BuildCommit, string ReleaseCommit), BuildFreshness> _freshnessByCommits = [];
    private CachedLookup? _cachedLookup;

    public LatestVersionService(GitHubReleaseClient gitHubReleaseClient, UpdateSettings settings, AppBuild appBuild, TooNewResourceService tooNewResourceService, TimeProvider timeProvider, ILogger<LatestVersionService> logger)
    {
        _gitHubReleaseClient = gitHubReleaseClient;
        _settings = settings;
        _appBuild = appBuild;
        _tooNewResourceService = tooNewResourceService;
        _timeProvider = timeProvider;
        _logger = logger;
    }

    /// <summary>
    /// The latest release, how the Api's build and the build with <paramref name="askedCommit"/> (when given) compare with it, and the fetchable resources that were
    ///  too new for the Api.
    /// </summary>
    /// <exception cref="OperationCanceledException">The request was cancelled; nothing it asked is kept.</exception>
    public async Task<LatestVersion> GetAsync(string? askedCommit, CancellationToken cancellationToken)
    {
        CachedLookup lookup = await GetLookupAsync(cancellationToken);
        BuildFreshness apiBuild = await CompareAsync(_appBuild.Commit, lookup.Release, cancellationToken);
        BuildFreshness? askedBuild = askedCommit is null ? null : await CompareAsync(askedCommit, lookup.Release, cancellationToken);

        return new LatestVersion
        {
            Lookup = lookup.Lookup,
            Release = lookup.Release,
            ApiBuild = apiBuild,
            AskedBuild = askedBuild,
            TooNewResources = _tooNewResourceService.FileNames
        };
    }

    private async Task<CachedLookup> GetLookupAsync(CancellationToken cancellationToken)
    {
        await _lookupLock.WaitAsync(cancellationToken);
        try
        {
            if (_cachedLookup is not null && _cachedLookup.ExpiresAt > _timeProvider.GetUtcNow())
                return _cachedLookup;

            _cachedLookup = await LookUpAsync(cancellationToken);
            return _cachedLookup;
        }
        finally
        {
            _lookupLock.Release();
        }
    }

    // A request that was cancelled is not an answer of GitHub's, so its exception goes on and nothing is kept.
    private async Task<CachedLookup> LookUpAsync(CancellationToken cancellationToken)
    {
        DateTimeOffset now = _timeProvider.GetUtcNow();
        if (_settings.Repository is not string repository)
            return new CachedLookup(ReleaseLookup.Unreachable, null, now + _settings.CheckInterval);

        try
        {
            (ReleaseLookup lookup, GitHubRelease? release) = await _gitHubReleaseClient.FindLatestReleaseAsync(repository, cancellationToken);
            TimeSpan keptFor = lookup == ReleaseLookup.Unreachable ? _settings.FailedCheckRetryInterval : _settings.CheckInterval;

            return new CachedLookup(lookup, release?.Info, now + keptFor);
        }
        catch (Exception exception) when (exception is HttpRequestException or TaskCanceledException or JsonException && !cancellationToken.IsCancellationRequested)
        {
            _logger.LogWarning(exception, "The latest release could not be read from GitHub.");

            return new CachedLookup(ReleaseLookup.Unreachable, null, now + _settings.FailedCheckRetryInterval);
        }
    }

    private async Task<BuildFreshness> CompareAsync(string? buildCommit, ReleaseInfo? release, CancellationToken cancellationToken)
    {
        if (release is null || _settings.Repository is not string repository || buildCommit is null || !IsCommit(buildCommit) || !IsCommit(release.Commit))
            return BuildFreshness.Unknown;

        (string BuildCommit, string ReleaseCommit) key = (buildCommit.ToLowerInvariant(), release.Commit.ToLowerInvariant());
        if (_freshnessByCommits.TryGetValue(key, out BuildFreshness known))
            return known;

        try
        {
            // Only an answer GitHub gave is kept; a refusal may be over the next time.
            BuildFreshness? freshness = await _gitHubReleaseClient.CompareAsync(repository, key.BuildCommit, key.ReleaseCommit, cancellationToken);
            if (freshness is not BuildFreshness answer)
                return BuildFreshness.Unknown;

            _freshnessByCommits[key] = answer;
            return answer;
        }
        catch (Exception exception) when (exception is HttpRequestException or TaskCanceledException or JsonException && !cancellationToken.IsCancellationRequested)
        {
            _logger.LogWarning(exception, "GitHub could not compare a build with the latest release.");

            return BuildFreshness.Unknown;
        }
    }

    private static bool IsCommit(string text) =>
        text.Length is >= ShortestCommitLength and <= LongestCommitLength && text.All(Uri.IsHexDigit);

    // What GitHub answered, and until when it counts.
    private sealed class CachedLookup
    {
        public ReleaseLookup Lookup { get; }

        public ReleaseInfo? Release { get; }

        public DateTimeOffset ExpiresAt { get; }

        public CachedLookup(ReleaseLookup lookup, ReleaseInfo? release, DateTimeOffset expiresAt)
        {
            Lookup = lookup;
            Release = release;
            ExpiresAt = expiresAt;
        }
    }
}
