using System.Net.Http.Json;
using System.Text.Json;
using AzurLaneModManager.ApiContract;
using AzurLaneModManager.ApiContract.Requests.FetchableResources;
using AzurLaneModManager.ApiContract.Updates;
using AzurLaneModManager.ApiSearch.Discovery;
using AzurLaneModManager.Events;

namespace AzurLaneModManager.FetchableResources;

/// <summary>
/// Tells the app when the mod server holds another version of a fetchable resource (<see cref="FetchableResourceChanged"/>), so the data the app shows
///  follows the mod server's.
/// It asks the mod server's versions only when needed: when the mod server is found, and when a part of the app asks with <see cref="CheckAsync"/>; never on a timer.
/// </summary>
public sealed class FetchableResourceVersionService : IDisposable
{
    /// <summary>
    /// The name of the <see cref="HttpClient"/> the checks use.
    /// </summary>
    public const string HttpClientName = nameof(FetchableResourceVersionService);

    // Short, as a part of the app may wait for the check before it goes on.
    internal static readonly TimeSpan RequestTimeout = TimeSpan.FromSeconds(10);
    private static readonly JsonSerializerOptions JsonOptions = ApiJson.CreateOptions();

    private readonly IApiDiscovery _apiDiscovery;
    private readonly IEventBus _eventBus;
    private readonly IHttpClientFactory _httpClientFactory;
    // One check at a time, so a check that waits behind another one sees the resources that one read again.
    private readonly SemaphoreSlim _checkLock = new SemaphoreSlim(1, 1);
    private readonly IDisposable _discoverySubscription;
    private readonly Dictionary<string, string> _seenVersions = [];
    // The mod server the seen versions are of; another one's resources are all told again.
    private Uri? _seenApiUri;

    public FetchableResourceVersionService(IApiDiscovery apiDiscovery, IEventBus eventBus, IHttpClientFactory httpClientFactory)
    {
        _apiDiscovery = apiDiscovery;
        _eventBus = eventBus;
        _httpClientFactory = httpClientFactory;

        // Subscribed before the search starts, so the first find is never missed.
        _discoverySubscription = eventBus.Subscribe<ApiDiscoveryStateChanged>(OnApiDiscoveryStateChangedAsync);
    }

    /// <summary>
    /// Ask the mod server that was found which versions it holds, and publish a <see cref="FetchableResourceChanged"/> for each resource of another version than
    ///  seen last.
    /// Completes once every handler of those events has finished, so the data is read again by then.
    /// Does nothing while no mod server is found, and when it cannot be reached or answers something else.
    /// </summary>
    public Task CheckAsync() =>
        _apiDiscovery.Api is DiscoveredApi api ? CheckApiAsync(api) : Task.CompletedTask;

    public void Dispose()
    {
        _discoverySubscription.Dispose();
        _checkLock.Dispose();
    }

    private Task OnApiDiscoveryStateChangedAsync(ApiDiscoveryStateChanged discoveryChange) =>
        discoveryChange.Api is DiscoveredApi api ? CheckApiAsync(api) : Task.CompletedTask;

    private async Task CheckApiAsync(DiscoveredApi api)
    {
        await _checkLock.WaitAsync();
        try
        {
            FetchableResourceVersions? versions = await ReadVersionsAsync(api);
            if (versions is null)
                return;

            if (_seenApiUri != api.BaseUri)
            {
                _seenVersions.Clear();
                _seenApiUri = api.BaseUri;
            }

            foreach ((string fileName, string version) in versions.Versions)
                await TellWhenChangedAsync(api, fileName, version);
        }
        finally
        {
            _checkLock.Release();
        }
    }

    // A resource the mod server has not fetched yet has no version, and nothing to read.
    private async Task TellWhenChangedAsync(DiscoveredApi api, string fileName, string version)
    {
        if (string.IsNullOrEmpty(version))
            return;
        if (_seenVersions.GetValueOrDefault(fileName) == version)
            return;

        _seenVersions[fileName] = version;
        await _eventBus.PublishAsync(new FetchableResourceChanged(api, fileName, version));
    }

    private async Task<FetchableResourceVersions?> ReadVersionsAsync(DiscoveredApi api)
    {
        try
        {
            using HttpRequestMessage request = new GetFetchableResourceVersionsRequest().ToHttpRequest(api.BaseUri);
            using HttpResponseMessage response = await _httpClientFactory.CreateClient(HttpClientName).SendAsync(request);
            if (!response.IsSuccessStatusCode)
                return null;

            return await response.Content.ReadFromJsonAsync<FetchableResourceVersions>(JsonOptions);
        }
        catch (Exception exception) when (exception is HttpRequestException or TaskCanceledException or JsonException or IOException or NotSupportedException)
        {
            return null;
        }
    }
}
