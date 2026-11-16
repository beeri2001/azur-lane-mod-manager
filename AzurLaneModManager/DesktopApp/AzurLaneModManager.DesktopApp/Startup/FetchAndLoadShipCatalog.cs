using System.Net;
using System.Text.Json;
using AzurLaneModManager.ApiContract.Updates;
using AzurLaneModManager.ApiSearch.Discovery;
using AzurLaneModManager.DesktopApp.ApiIntegration.Clients;
using AzurLaneModManager.Events;
using AzurLaneModManager.FetchableResources;
using AzurLaneModManager.Ships.Fetching;
using AzurLaneModManager.Ships;

namespace AzurLaneModManager.DesktopApp.Startup;

/// <summary>
/// The app knows the mod server's ships (<see cref="ShipService"/>) from the moment it finds the mod server, and reads them again each time the mod server holds
///  another version of them (<see cref="FetchableResourceChanged"/>).
/// When they cannot be read, the app keeps the ships it knew.
/// </summary>
public sealed class FetchAndLoadShipCatalog : IStartupJob
{
    private readonly FetchableResourceVersionService _fetchableResourceVersionService;
    private readonly ShipCatalogClient _shipCatalogClient;
    private readonly ShipService _shipService;

    public string Description => "Reading the mod server's ships";

    public FetchAndLoadShipCatalog(FetchableResourceVersionService fetchableResourceVersionService, ShipCatalogClient shipCatalogClient, ShipService shipService, IEventBus eventBus)
    {
        _fetchableResourceVersionService = fetchableResourceVersionService;
        _shipCatalogClient = shipCatalogClient;
        _shipService = shipService;

        // Subscribed, and the version check created, before the search starts, so the first find is never missed.
        eventBus.Subscribe<FetchableResourceChanged>(OnFetchableResourceChangedAsync);
    }

    /// <summary>
    /// Reads the ships of a mod server that was found already.
    /// </summary>
    public Task RunAsync() =>
        _fetchableResourceVersionService.CheckAsync();

    private Task OnFetchableResourceChangedAsync(FetchableResourceChanged change) =>
        change.FileName == FetchableResourceNames.Ships ? LoadAsync(change.Api) : Task.CompletedTask;

    private async Task LoadAsync(DiscoveredApi api)
    {
        try
        {
            ShipData data = await _shipCatalogClient.GetShipsAsync(api, CancellationToken.None);
            _shipService.Show(data.Ships);
        }
        // The mod server went away or answered something else: the ships known before stay, until it holds another version of them or is found again.
        catch (Exception exception) when (exception is HttpRequestException or TaskCanceledException or WebException or JsonException or ModServerRefusedException)
        {
        }
    }
}
