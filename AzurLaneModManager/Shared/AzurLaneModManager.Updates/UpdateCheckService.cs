using System.Net.Http.Json;
using System.Text.Json;
using AzurLaneModManager.ApiContract;
using AzurLaneModManager.ApiContract.Requests.Versions;
using AzurLaneModManager.ApiContract.Updates;
using AzurLaneModManager.ApiSearch;
using AzurLaneModManager.Events;

namespace AzurLaneModManager.Updates;

/// <summary>
/// The app's update check: each time the mod server is found, the app asks it (the mod server is the only part of the suite that asks GitHub) for the latest
///  release and how this build (<see cref="AppBuild.Commit"/>) compares with it, and whether it could still read the ship list it fetched last.
/// Nothing is downloaded or installed.
/// Publishes <see cref="UpdateStatusChanged"/>.
/// </summary>
public sealed class UpdateCheckService : IDisposable
{
    // The mod server asks GitHub, which it may have to do first.
    private static readonly TimeSpan RequestTimeout = TimeSpan.FromSeconds(30);
    private static readonly IReadOnlyDictionary<BuildFreshness, UpdateState> StatesByFreshness = new Dictionary<BuildFreshness, UpdateState>
    {
        [BuildFreshness.Outdated] = UpdateState.NewerVersion,
        [BuildFreshness.UpToDate] = UpdateState.UpToDate,
        [BuildFreshness.Unknown] = UpdateState.NotComparable
    };

    private readonly AppBuild _appBuild;
    private readonly IEventBus _eventBus;
    private readonly JsonSerializerOptions _jsonOptions = ApiJson.CreateOptions();
    // Not through the system's proxy, as the search for the mod server: it is on this PC or the local network.
    private readonly HttpClient _httpClient = new HttpClient(new SocketsHttpHandler { UseProxy = false }) { Timeout = RequestTimeout };
    private readonly Lock _lock = new Lock();
    private readonly IDisposable _discoverySubscription;
    // Counts the checks, so the answer of a check that a later one overtook is dropped.
    private int _checkNumber;
    private UpdateStatus _status = new UpdateStatus(UpdateState.NotChecked, null, false, false);

    public UpdateStatus Status
    {
        get
        {
            lock (_lock)
                return _status;
        }
    }

    public UpdateCheckService(AppBuild appBuild, IEventBus eventBus)
    {
        _appBuild = appBuild;
        _eventBus = eventBus;

        _discoverySubscription = eventBus.Subscribe<ApiDiscoveryStateChanged>(OnApiDiscoveryStateChangedAsync);
    }

    /// <summary>
    /// Ask <paramref name="api"/> again, for example after the user asked to check.
    /// </summary>
    public async Task CheckAsync(DiscoveredApi api)
    {
        int checkNumber;
        lock (_lock)
            checkNumber = ++_checkNumber;

        Report(checkNumber, new UpdateStatus(UpdateState.Checking, null, false, false));
        Report(checkNumber, await AskAsync(api));
    }

    public void Dispose()
    {
        _discoverySubscription.Dispose();
        _httpClient.Dispose();
    }

    private Task OnApiDiscoveryStateChangedAsync(ApiDiscoveryStateChanged discoveryChange) =>
        discoveryChange.Api is DiscoveredApi api ? CheckAsync(api) : Task.CompletedTask;

    private async Task<UpdateStatus> AskAsync(DiscoveredApi api)
    {
        try
        {
            using HttpRequestMessage request = new GetLatestVersionRequest(_appBuild.Commit).ToHttpRequest(api.BaseUri);
            using HttpResponseMessage response = await _httpClient.SendAsync(request);
            if (!response.IsSuccessStatusCode)
                return new UpdateStatus(UpdateState.CouldNotCheck, null, false, false);

            LatestVersion? latest = await response.Content.ReadFromJsonAsync<LatestVersion>(_jsonOptions);

            return latest is null ? new UpdateStatus(UpdateState.CouldNotCheck, null, false, false) : ToStatus(latest);
        }
        catch (Exception exception) when (exception is HttpRequestException or TaskCanceledException or JsonException or IOException or NotSupportedException)
        {
            return new UpdateStatus(UpdateState.CouldNotCheck, null, false, false);
        }
    }

    // The mod server tells which fetched files it could not read also when it could not look at the releases.
    private static UpdateStatus ToStatus(LatestVersion latest)
    {
        bool isModServerOutdated = latest.ApiBuild == BuildFreshness.Outdated;
        bool isShipListTooNew = latest.TooNewResources.Contains(FetchableResourceNames.Ships);
        if (latest.Lookup == ReleaseLookup.NoRelease)
            return new UpdateStatus(UpdateState.NoRelease, null, false, isShipListTooNew);

        if (latest.Lookup != ReleaseLookup.Found || latest.Release is null)
            return new UpdateStatus(UpdateState.CouldNotCheck, null, false, isShipListTooNew);

        UpdateState state = latest.AskedBuild is BuildFreshness askedBuild
            ? StatesByFreshness.GetValueOrDefault(askedBuild, UpdateState.NotComparable)
            : UpdateState.NotComparable;

        return new UpdateStatus(state, latest.Release, isModServerOutdated, isShipListTooNew);
    }

    // Only the latest check reports; one it overtook stays quiet.
    private void Report(int checkNumber, UpdateStatus status)
    {
        lock (_lock)
        {
            if (checkNumber != _checkNumber)
                return;

            _status = status;
        }

        _eventBus.Publish(new UpdateStatusChanged(status));
    }
}
