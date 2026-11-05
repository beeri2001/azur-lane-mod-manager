using System.Net;
using System.Text.Json;
using AzurLaneModManager.ApiContract.Discovery;
using AzurLaneModManager.DesktopApp.ApiIntegration.Clients;
using AzurLaneModManager.Events;
using AzurLaneModManager.Ships;

namespace AzurLaneModManager.DesktopApp.Startup;

/// <summary>
/// The app knows the mod server's ships (<see cref="ShipService"/>) from the moment it finds the mod server, and again
/// each time it finds one. When they cannot be read, the app keeps the ships it knew.
/// </summary>
public sealed class ShipCatalogLoading : IStartupWork
{
    private readonly IApiDiscovery _apiDiscovery;
    private readonly ShipCatalogClient _shipCatalogClient;
    private readonly ShipService _shipService;

    public string Description => "Reading the mod server's ships";

    public ShipCatalogLoading(IApiDiscovery apiDiscovery, ShipCatalogClient shipCatalogClient, ShipService shipService, IEventBus eventBus)
    {
        _apiDiscovery = apiDiscovery;
        _shipCatalogClient = shipCatalogClient;
        _shipService = shipService;

        // Subscribed before the search starts, so the first find is never missed.
        eventBus.Subscribe<ApiDiscoveryStateChanged>(OnApiDiscoveryStateChanged);
    }

    public Task RunAsync() =>
        _apiDiscovery.State == ApiDiscoveryState.Found && _apiDiscovery.Api is DiscoveredApi api ? LoadAsync(api) : Task.CompletedTask;

    private Task OnApiDiscoveryStateChanged(ApiDiscoveryStateChanged discoveryChange) =>
        discoveryChange.State == ApiDiscoveryState.Found && discoveryChange.Api is DiscoveredApi api ? LoadAsync(api) : Task.CompletedTask;

    private async Task LoadAsync(DiscoveredApi api)
    {
        try
        {
            ShipData data = await _shipCatalogClient.GetShipsAsync(api, CancellationToken.None);
            _shipService.Show(data.Ships);
        }
        // The mod server went away or answered something else: the ships known before stay, until it is found again.
        catch (Exception exception) when (exception is HttpRequestException or TaskCanceledException or WebException or JsonException or ModServerRefusedException)
        {
        }
    }
}
