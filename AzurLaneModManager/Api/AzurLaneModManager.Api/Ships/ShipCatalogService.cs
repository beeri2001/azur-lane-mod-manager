using AzurLaneModManager.Ships;
using AzurLaneModManager.Ships.Data;

namespace AzurLaneModManager.Api.Ships;

/// <summary>
/// The ships the Api serves, from its ship catalog, and fetching the ship data again (<see cref="ShipDataRefresher"/> does
/// that regularly). The catalog keeps the last data fetched, so the Api still serves it while the address cannot be
/// reached; before the first fetch it is empty.
/// </summary>
public sealed class ShipCatalogService
{
    private readonly ShipCatalogStore _shipCatalogStore;
    private readonly ShipDataClient _shipDataClient;
    private readonly ShipDataSettings _settings;

    public ShipCatalogService(ShipCatalogStore shipCatalogStore, ShipDataClient shipDataClient, ShipDataSettings settings)
    {
        _shipCatalogStore = shipCatalogStore;
        _shipDataClient = shipDataClient;
        _settings = settings;
    }

    /// <summary>
    /// The ship data the catalog holds: its version (empty before the first fetch), and every ship with its skins.
    /// </summary>
    public async Task<ShipData> GetAsync(CancellationToken cancellationToken)
    {
        string? version = await _shipCatalogStore.GetDataVersionAsync(cancellationToken);
        IReadOnlyList<Ship> ships = await _shipCatalogStore.GetShipsAsync(cancellationToken);

        return new ShipData { Version = version ?? string.Empty, Ships = ships.ToList() };
    }

    /// <summary>
    /// Fetch the ship data from <see cref="ShipDataSettings.Address"/>, and replace what the catalog holds when it is
    /// another version.
    /// </summary>
    /// <exception cref="OperationCanceledException"><paramref name="cancellationToken"/> was cancelled.</exception>
    public async Task<ShipDataRefreshOutcome> RefreshAsync(CancellationToken cancellationToken)
    {
        ShipData data;
        try
        {
            data = await _shipDataClient.FetchAsync(_settings.Address, cancellationToken);
        }
        catch (HttpRequestException)
        {
            return ShipDataRefreshOutcome.Unreachable;
        }
        catch (TaskCanceledException) when (!cancellationToken.IsCancellationRequested)
        {
            return ShipDataRefreshOutcome.Unreachable;
        }
        catch (InvalidDataException)
        {
            return ShipDataRefreshOutcome.NotShipData;
        }

        string? storedVersion = await _shipCatalogStore.GetDataVersionAsync(cancellationToken);
        if (storedVersion == data.Version)
            return ShipDataRefreshOutcome.AlreadyCurrent;

        await _shipCatalogStore.ReplaceAsync(data, cancellationToken);

        return ShipDataRefreshOutcome.Replaced;
    }
}
