using System.Text.Json;
using AzurLaneModManager.Api.FetchableResources;
using AzurLaneModManager.ApiContract;
using AzurLaneModManager.ApiContract.Updates;

namespace AzurLaneModManager.Api.Updates;

/// <summary>
/// The suite's latest release, as the Api tells the apps (<see cref="LatestVersion"/>) with the fetchable resources that were too new for it: the Api is the only part
///  of the suite that asks GitHub.
/// The answer is kept for <see cref="UpdateSettings.CheckInterval"/> (an answer GitHub could not give, for <see cref="UpdateSettings.FailedCheckRetryInterval"/>).
/// The release GitHub gave last is also kept on disk (<see cref="KeptReleaseStore"/>), with how the builds GitHub compared with it compare, and offered while GitHub
///  cannot be reached; GitHub answering without a release (withdrawn, a repository it no longer shows, a tag it no longer has) ends that.
/// The kept release's files are offered through <see cref="ReleaseFileService"/>, and downloaded at once while the Api's own build is behind the release (unless
///  <see cref="UpdateSettings.DownloadsReleaseFiles"/> is off).
/// Nothing is checked while nobody asks.
/// </summary>
public sealed class LatestVersionService
{
    // A git commit in hexadecimal, shortened or full: anything else is never sent on to GitHub.
    private const int ShortestCommitLength = 7;
    private const int LongestCommitLength = 64;
    private static readonly IReadOnlyDictionary<string, GitHubReleaseFile> NoFiles = new Dictionary<string, GitHubReleaseFile>();

    private readonly GitHubReleaseClient _gitHubReleaseClient;
    private readonly UpdateSettings _settings;
    private readonly AppBuild _appBuild;
    private readonly TooNewResourceService _tooNewResourceService;
    private readonly KeptReleaseStore _keptReleaseStore;
    private readonly ReleaseFileService _releaseFileService;
    private readonly TimeProvider _timeProvider;
    private readonly ILogger<LatestVersionService> _logger;
    // One look at GitHub at a time; the requests meanwhile wait for its answer.
    private readonly SemaphoreSlim _lookupLock = new SemaphoreSlim(1, 1);
    // One change of the kept release at a time, so a comparison saved late does not bring back a release a newer one replaced.
    private readonly SemaphoreSlim _keptReleaseLock = new SemaphoreSlim(1, 1);
    private CachedLookup? _cachedLookup;
    private KeptRelease? _keptRelease;
    private bool _keptReleaseRead;

    public LatestVersionService(GitHubReleaseClient gitHubReleaseClient, UpdateSettings settings, AppBuild appBuild, TooNewResourceService tooNewResourceService, KeptReleaseStore keptReleaseStore, ReleaseFileService releaseFileService, TimeProvider timeProvider, ILogger<LatestVersionService> logger)
    {
        _gitHubReleaseClient = gitHubReleaseClient;
        _settings = settings;
        _appBuild = appBuild;
        _tooNewResourceService = tooNewResourceService;
        _keptReleaseStore = keptReleaseStore;
        _releaseFileService = releaseFileService;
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
        BuildFreshness apiBuild = await CompareAsync(_appBuild.Commit, lookup, cancellationToken);
        BuildFreshness? askedBuild = askedCommit is null ? null : await CompareAsync(askedCommit, lookup, cancellationToken);
        if (lookup.Release is not null && apiBuild == BuildFreshness.Outdated && _settings.DownloadsReleaseFiles)
            _releaseFileService.StartMissingDownloads();

        return new LatestVersion
        {
            Lookup = lookup.Lookup,
            Release = lookup.Release,
            KeptReleaseFoundAt = lookup.KeptReleaseFoundAt,
            Files = DescribeFiles(lookup.Files),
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
            return new CachedLookup(ReleaseLookup.Unreachable, null, null, NoFiles, now + _settings.CheckInterval);

        await ReadKeptReleaseOnceAsync(cancellationToken);
        try
        {
            (ReleaseLookup lookup, GitHubRelease? release) = await _gitHubReleaseClient.FindLatestReleaseAsync(repository, cancellationToken);
            if (release is not null)
            {
                await KeepAsync(release, now);
                return new CachedLookup(lookup, release.Info, null, release.Files, now + _settings.CheckInterval);
            }

            // GitHub answered without a release (it was withdrawn, the repository is no longer shown, or its tag is gone), so the kept one is not offered again.
            await ForgetKeptReleaseAsync();
            TimeSpan keptFor = lookup == ReleaseLookup.Unreachable ? _settings.FailedCheckRetryInterval : _settings.CheckInterval;
            return new CachedLookup(lookup, null, null, NoFiles, now + keptFor);
        }
        catch (Exception exception) when (exception is HttpRequestException or TaskCanceledException or JsonException && !cancellationToken.IsCancellationRequested)
        {
            _logger.LogWarning(exception, "The latest release could not be read from GitHub.");

            DateTimeOffset retryAt = now + _settings.FailedCheckRetryInterval;
            return _keptRelease is KeptRelease kept
                ? new CachedLookup(ReleaseLookup.Found, kept.Info, kept.FoundAt, kept.Files, retryAt)
                : new CachedLookup(ReleaseLookup.Unreachable, null, null, NoFiles, retryAt);
        }
    }

    // A kept release that cannot be read is as none: GitHub gives it again once it can be reached.
    private async Task ReadKeptReleaseOnceAsync(CancellationToken cancellationToken)
    {
        if (_keptReleaseRead)
            return;

        await _keptReleaseLock.WaitAsync(cancellationToken);
        try
        {
            _keptRelease = await _keptReleaseStore.ReadAsync(cancellationToken);
            _keptReleaseRead = true;
        }
        catch (Exception exception) when (exception is JsonException or IOException or UnauthorizedAccessException)
        {
            _logger.LogWarning(exception, "The kept latest release could not be read.");
            _keptReleaseRead = true;
        }
        finally
        {
            // Without a kept release, the files left from an earlier one are deleted.
            if (_keptReleaseRead)
                _releaseFileService.OfferFiles(_keptRelease?.Files ?? NoFiles);
            _keptReleaseLock.Release();
        }
    }

    // The comparisons GitHub made stay with the release for as long as it is the same release.
    private async Task KeepAsync(GitHubRelease release, DateTimeOffset foundAt)
    {
        await _keptReleaseLock.WaitAsync(CancellationToken.None);
        try
        {
            IReadOnlyDictionary<string, BuildFreshness> comparisons = _keptRelease is not null && IsSameRelease(_keptRelease, release.Info)
                ? _keptRelease.Comparisons
                : new Dictionary<string, BuildFreshness>();
            _keptRelease = new KeptRelease(release.Info, release.Files, foundAt, comparisons);
            _releaseFileService.OfferFiles(release.Files);
            await SaveKeptReleaseAsync(_keptRelease);
        }
        finally
        {
            _keptReleaseLock.Release();
        }
    }

    private async Task ForgetKeptReleaseAsync()
    {
        await _keptReleaseLock.WaitAsync(CancellationToken.None);
        try
        {
            _keptRelease = null;
            _releaseFileService.OfferFiles(NoFiles);
            _keptReleaseStore.Delete();
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            _logger.LogWarning(exception, "The kept latest release could not be deleted.");
        }
        finally
        {
            _keptReleaseLock.Release();
        }
    }

    // A comparison that arrives after a newer release replaced this one is of no use any more.
    private async Task KeepComparisonAsync(ReleaseInfo release, string buildCommit, BuildFreshness freshness)
    {
        await _keptReleaseLock.WaitAsync(CancellationToken.None);
        try
        {
            if (_keptRelease is null || !IsSameRelease(_keptRelease, release))
                return;

            _keptRelease = _keptRelease.WithComparison(buildCommit, freshness);
            await SaveKeptReleaseAsync(_keptRelease);
        }
        finally
        {
            _keptReleaseLock.Release();
        }
    }

    // A release that cannot be saved is still kept for as long as the Api runs.
    // A save is not cancelled with the request that led to it, so the file never falls behind the release kept in memory.
    private async Task SaveKeptReleaseAsync(KeptRelease release)
    {
        try
        {
            await _keptReleaseStore.SaveAsync(release, CancellationToken.None);
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            _logger.LogWarning(exception, "The latest release could not be kept.");
        }
    }

    // While GitHub cannot be reached, only what it compared before is known: asking it would only wait for it again.
    private async Task<BuildFreshness> CompareAsync(string? buildCommit, CachedLookup lookup, CancellationToken cancellationToken)
    {
        ReleaseInfo? release = lookup.Release;
        if (release is null || _settings.Repository is not string repository || buildCommit is null || !IsCommit(buildCommit) || !IsCommit(release.Commit))
            return BuildFreshness.Unknown;

        string build = buildCommit.ToLowerInvariant();
        string releaseCommit = release.Commit.ToLowerInvariant();
        if (build == releaseCommit)
            return BuildFreshness.UpToDate;

        KeptRelease? kept = _keptRelease;
        if (kept is not null && IsSameRelease(kept, release) && kept.Comparisons.TryGetValue(build, out BuildFreshness known))
            return known;

        if (lookup.KeptReleaseFoundAt is not null)
            return BuildFreshness.Unknown;

        try
        {
            // Only an answer GitHub gave is kept; a refusal may be over the next time.
            BuildFreshness? freshness = await _gitHubReleaseClient.CompareAsync(repository, build, releaseCommit, cancellationToken);
            if (freshness is not BuildFreshness answer)
                return BuildFreshness.Unknown;

            await KeepComparisonAsync(release, build, answer);
            return answer;
        }
        catch (Exception exception) when (exception is HttpRequestException or TaskCanceledException or JsonException && !cancellationToken.IsCancellationRequested)
        {
            _logger.LogWarning(exception, "GitHub could not compare a build with the latest release.");

            return BuildFreshness.Unknown;
        }
    }

    // The files of the release this answer names, also while a newer release is being offered meanwhile: a file the Api offers for another digest is not this release's.
    private IReadOnlyDictionary<string, ReleaseFileStatus> DescribeFiles(IReadOnlyDictionary<string, GitHubReleaseFile> files)
    {
        IReadOnlyDictionary<string, ReleaseFileStatus> offered = _releaseFileService.GetStatuses();
        Dictionary<string, ReleaseFileStatus> statuses = [];
        foreach ((string kind, GitHubReleaseFile file) in files)
        {
            statuses[kind] = offered.TryGetValue(kind, out ReleaseFileStatus? status) && status.Sha256 == file.Sha256
                ? status
                : new ReleaseFileStatus { State = ReleaseFileState.NotDownloaded, Size = file.Size, Sha256 = file.Sha256 };
        }

        return statuses;
    }

    private static bool IsSameRelease(KeptRelease kept, ReleaseInfo release) =>
        kept.Info.Tag == release.Tag && string.Equals(kept.Info.Commit, release.Commit, StringComparison.OrdinalIgnoreCase);

    private static bool IsCommit(string text) =>
        text.Length is >= ShortestCommitLength and <= LongestCommitLength && text.All(Uri.IsHexDigit);

    // What GitHub answered, or the kept release while GitHub cannot be reached, and until when it counts.
    private sealed class CachedLookup
    {
        public ReleaseLookup Lookup { get; }

        public ReleaseInfo? Release { get; }

        /// <summary>
        /// When GitHub last gave <see cref="Release"/>, when it is the kept release; null when GitHub gave it just now.
        /// </summary>
        public DateTimeOffset? KeptReleaseFoundAt { get; }

        /// <summary>
        /// The files of <see cref="Release"/> by their kind; empty without a release.
        /// </summary>
        public IReadOnlyDictionary<string, GitHubReleaseFile> Files { get; }

        public DateTimeOffset ExpiresAt { get; }

        public CachedLookup(ReleaseLookup lookup, ReleaseInfo? release, DateTimeOffset? keptReleaseFoundAt, IReadOnlyDictionary<string, GitHubReleaseFile> files, DateTimeOffset expiresAt)
        {
            Lookup = lookup;
            Release = release;
            KeptReleaseFoundAt = keptReleaseFoundAt;
            Files = files;
            ExpiresAt = expiresAt;
        }
    }
}
