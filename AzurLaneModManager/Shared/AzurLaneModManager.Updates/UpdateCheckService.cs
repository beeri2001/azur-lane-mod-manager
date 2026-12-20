using System.Net.Http.Json;
using System.Text.Json;
using AzurLaneModManager.ApiContract;
using AzurLaneModManager.ApiContract.Requests.Versions;
using AzurLaneModManager.ApiContract.Updates;
using AzurLaneModManager.ApiSearch.Discovery;
using AzurLaneModManager.Events;

namespace AzurLaneModManager.Updates;

/// <summary>
/// The app's update check: each time the mod server is found, and again while the app runs (<see cref="VersionRecheckService"/>), the app asks it (the mod server is the only part of the suite that asks GitHub) for the latest
///  release and how this build (<see cref="AppBuild.Commit"/>) compares with it, and whether it could still read the ship list it fetched last.
/// Nothing is downloaded or installed.
/// Publishes <see cref="UpdateStatusChanged"/>.
/// </summary>
public sealed class UpdateCheckService : IDisposable
{
    /// <summary>
    /// The name of the <see cref="HttpClient"/> the checks use.
    /// </summary>
    public const string HttpClientName = nameof(UpdateCheckService);

    // The mod server asks GitHub, which it may have to do first.
    internal static readonly TimeSpan RequestTimeout = TimeSpan.FromSeconds(30);
    private static readonly IReadOnlyDictionary<BuildFreshness, UpdateState> StatesByFreshness = new Dictionary<BuildFreshness, UpdateState>
    {
        [BuildFreshness.Outdated] = UpdateState.NewerVersion,
        [BuildFreshness.UpToDate] = UpdateState.UpToDate,
        [BuildFreshness.Unknown] = UpdateState.NotComparable
    };
    private static readonly IReadOnlySet<string> NoFileKinds = new HashSet<string>();

    private readonly AppBuild _appBuild;
    private readonly IEventBus _eventBus;
    private readonly IHttpClientFactory _httpClientFactory;
    private readonly JsonSerializerOptions _jsonOptions = ApiJson.CreateOptions();
    private readonly Lock _lock = new Lock();
    private readonly IDisposable _discoverySubscription;
    // One per check, cancelled under the lock when a later check starts: the overtaken check's request stops, and its answer is dropped.
    // A cancelled one is not disposed, since a request that was given its token may still hold it.
    private CancellationTokenSource _checkCancellation = new CancellationTokenSource();
    private UpdateStatus _status = new UpdateStatus(UpdateState.NotChecked, null, false, false, NoFileKinds);

    public UpdateStatus Status
    {
        get
        {
            lock (_lock)
                return _status;
        }
    }

    public UpdateCheckService(AppBuild appBuild, IEventBus eventBus, IHttpClientFactory httpClientFactory)
    {
        _appBuild = appBuild;
        _eventBus = eventBus;
        _httpClientFactory = httpClientFactory;

        _discoverySubscription = eventBus.Subscribe<ApiDiscoveryStateChanged>(OnApiDiscoveryStateChangedAsync);
    }

    /// <summary>
    /// Ask <paramref name="api"/> again, for example after the user asked to check.
    /// </summary>
    public async Task CheckAsync(DiscoveredApi api)
    {
        CancellationToken cancellationToken;
        lock (_lock)
        {
            _checkCancellation.Cancel();
            _checkCancellation = new CancellationTokenSource();
            cancellationToken = _checkCancellation.Token;
        }

        Report(new UpdateStatus(UpdateState.Checking, null, false, false, NoFileKinds), cancellationToken);
        Report(await AskAsync(api, cancellationToken), cancellationToken);
    }

    /// <summary>
    /// Ask <paramref name="api"/> again without saying so (<see cref="UpdateState.Checking"/>), for an app that keeps showing what it knows: only a different answer is
    ///  published.
    /// A known status stays when there is no answer, and nothing is asked while a check runs.
    /// </summary>
    public async Task RecheckAsync(DiscoveredApi api)
    {
        CancellationToken cancellationToken;
        lock (_lock)
        {
            if (_status.State == UpdateState.Checking)
                return;

            // The last check's token: a check that starts meanwhile overtakes this one too.
            cancellationToken = _checkCancellation.Token;
        }

        UpdateStatus status = await AskAsync(api, cancellationToken);
        if (status.State != UpdateState.CouldNotCheck && !status.SaysTheSameAs(Status))
            Report(status, cancellationToken);
    }

    public void Dispose()
    {
        lock (_lock)
            _checkCancellation.Cancel();

        _discoverySubscription.Dispose();
    }

    private Task OnApiDiscoveryStateChangedAsync(ApiDiscoveryStateChanged discoveryChange) =>
        discoveryChange.AnsweringApi is DiscoveredApi api ? CheckAsync(api) : Task.CompletedTask;

    // An overtaken check also ends as "could not check", which Report drops.
    private async Task<UpdateStatus> AskAsync(DiscoveredApi api, CancellationToken cancellationToken)
    {
        try
        {
            using HttpRequestMessage request = new GetLatestVersionRequest(_appBuild.Commit).ToHttpRequest(api.BaseUri);
            using HttpResponseMessage response = await _httpClientFactory.CreateClient(HttpClientName).SendAsync(request, cancellationToken);
            if (!response.IsSuccessStatusCode)
                return new UpdateStatus(UpdateState.CouldNotCheck, null, false, false, NoFileKinds);

            LatestVersion? latest = await response.Content.ReadFromJsonAsync<LatestVersion>(_jsonOptions, cancellationToken);

            return latest is null ? new UpdateStatus(UpdateState.CouldNotCheck, null, false, false, NoFileKinds) : ToStatus(latest);
        }
        catch (Exception exception) when (exception is HttpRequestException or OperationCanceledException or JsonException or IOException or NotSupportedException)
        {
            return new UpdateStatus(UpdateState.CouldNotCheck, null, false, false, NoFileKinds);
        }
    }

    // The mod server tells which fetched files it could not read also when it could not look at the releases.
    private static UpdateStatus ToStatus(LatestVersion latest)
    {
        bool isModServerOutdated = latest.ApiBuild == BuildFreshness.Outdated;
        bool isShipOrCharacterListTooNew = latest.TooNewResources.Contains(FetchableResourceNames.Ships) || latest.TooNewResources.Contains(FetchableResourceNames.Characters);
        if (latest.Lookup == ReleaseLookup.NoRelease)
            return new UpdateStatus(UpdateState.NoRelease, null, false, isShipOrCharacterListTooNew, NoFileKinds);

        if (latest.Lookup != ReleaseLookup.Found || latest.Release is null)
            return new UpdateStatus(UpdateState.CouldNotCheck, null, false, isShipOrCharacterListTooNew, NoFileKinds);

        UpdateState state = latest.AskedBuild is BuildFreshness askedBuild
            ? StatesByFreshness.GetValueOrDefault(askedBuild, UpdateState.NotComparable)
            : UpdateState.NotComparable;

        return new UpdateStatus(state, latest.Release, isModServerOutdated, isShipOrCharacterListTooNew, latest.Files.Keys.ToHashSet());
    }

    // Only the latest check reports; one it overtook stays quiet.
    private void Report(UpdateStatus status, CancellationToken cancellationToken)
    {
        lock (_lock)
        {
            if (cancellationToken.IsCancellationRequested)
                return;

            _status = status;
        }

        _eventBus.Publish(new UpdateStatusChanged(status));
    }
}
