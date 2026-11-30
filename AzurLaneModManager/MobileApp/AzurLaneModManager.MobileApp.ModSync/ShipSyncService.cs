using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using AzurLaneModManager.ApiContract;
using AzurLaneModManager.ApiContract.Requests.Ships;
using AzurLaneModManager.ApiContract.Updates;
using AzurLaneModManager.ApiSearch.Discovery;
using AzurLaneModManager.Events;
using AzurLaneModManager.FetchableResources;
using AzurLaneModManager.Ships.Fetching;
using AzurLaneModManager.Ships;
using AzurLaneModManager.Ships.Data;

namespace AzurLaneModManager.MobileApp.ModSync;

/// <summary>
/// Copies the Api's ships to the phone's own ship catalog each time the Api holds another version of them (<see cref="FetchableResourceChanged"/>, also when the Api
///  is found), so the phone knows the ships' names without the Api, and shows them (<see cref="ShipService"/>).
/// Separate from the mods' sync: the ships have no part in its status or progress.
/// When the ships cannot be fetched, or the Api has none, the phone keeps the ships it has.
/// </summary>
public sealed class ShipSyncService
{
    /// <summary>
    /// The name of the <see cref="HttpClient"/> the sync talks to the Api with.
    /// </summary>
    public const string HttpClientName = nameof(ShipSyncService);

    private static readonly JsonSerializerOptions JsonOptions = ApiJson.CreateOptions();

    private readonly IApiDiscovery _apiDiscovery;
    private readonly ShipCatalogStore _shipCatalogStore;
    private readonly ShipService _shipService;
    private readonly IHttpClientFactory _httpClientFactory;
    private readonly SemaphoreSlim _syncLock = new(1, 1);

    /// <param name="apiDiscovery">Finds the Api to sync with.</param>
    /// <param name="shipCatalogStore">The phone's ship catalog.</param>
    /// <param name="shipService">Where the phone's ships are shown.</param>
    /// <param name="eventBus">Tells when the Api holds another version of the ships.</param>
    /// <param name="httpClientFactory">Creates the client that talks to the Api (<see cref="HttpClientName"/>); its timeout is how long a request may take.</param>
    public ShipSyncService(IApiDiscovery apiDiscovery, ShipCatalogStore shipCatalogStore, ShipService shipService, IEventBus eventBus, IHttpClientFactory httpClientFactory)
    {
        _apiDiscovery = apiDiscovery;
        _shipCatalogStore = shipCatalogStore;
        _shipService = shipService;
        _httpClientFactory = httpClientFactory;

        eventBus.Subscribe<FetchableResourceChanged>(OnFetchableResourceChangedAsync);
    }

    /// <summary>
    /// Show the ships the phone's ship catalog holds, without the Api.
    /// Waits for a sync that is running, so it never shows ships older than those the sync shows.
    /// </summary>
    public async Task LoadAsync()
    {
        await _syncLock.WaitAsync();
        try
        {
            IReadOnlyList<Ship> ships = await _shipCatalogStore.GetShipsAsync(CancellationToken.None);
            _shipService.Show(ships);
        }
        finally
        {
            _syncLock.Release();
        }
    }

    /// <summary>
    /// Copy the ships of the Api that discovery found, unless the phone holds a current copy of their version (<see cref="ShipCatalogStore.HoldsCurrentCopyAsync"/>), and show them.
    /// Waits for a sync or a load that is running.
    /// </summary>
    public async Task SyncAsync()
    {
        await _syncLock.WaitAsync();
        try
        {
            if (_apiDiscovery.Api is DiscoveredApi api)
                await SyncWithApiAsync(api);
        }
        finally
        {
            _syncLock.Release();
        }
    }

    private Task OnFetchableResourceChangedAsync(FetchableResourceChanged change) =>
        change.FileName == FetchableResourceNames.Ships ? SyncAsync() : Task.CompletedTask;

    private async Task SyncWithApiAsync(DiscoveredApi api)
    {
        ShipData data;
        try
        {
            data = await FetchShipsAsync(api);
        }
        // An error status is an HttpRequestException too; HttpIOException (an answer cut off) is an IOException.
        catch (Exception exception) when (exception is HttpRequestException or HttpIOException or TaskCanceledException or WebException or JsonException)
        {
            return;
        }

        // An Api that has not fetched any ships yet has no version.
        if (string.IsNullOrEmpty(data.Version))
            return;

        // A copy with unknown values is copied again, as the Api reads it again after an update.
        if (await _shipCatalogStore.HoldsCurrentCopyAsync(data.Version, CancellationToken.None))
            return;

        await _shipCatalogStore.ReplaceAsync(data, CancellationToken.None);
        _shipService.Show(data.Ships);
    }

    private async Task<ShipData> FetchShipsAsync(DiscoveredApi api)
    {
        using HttpRequestMessage request = new GetShipsRequest().ToHttpRequest(api.BaseUri);
        using HttpResponseMessage response = await _httpClientFactory.CreateClient(HttpClientName).SendAsync(request);
        response.EnsureSuccessStatusCode();

        return await response.Content.ReadFromJsonAsync<ShipData>(JsonOptions)
            ?? throw new JsonException("The answer held no ship data.");
    }
}
