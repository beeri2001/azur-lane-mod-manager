using AzurLaneModManager.Api.FetchableResources;
using AzurLaneModManager.Ships;
using AzurLaneModManager.Ships.Data;

namespace AzurLaneModManager.Api.Ships;

/// <summary>
/// The ships the Api serves, from its ship catalog, which holds the last ship data fetched: the fetchable resource "ships.json".
/// While the data cannot be fetched the catalog keeps what it holds; before the first fetch it is empty.
/// </summary>
public sealed class ShipCatalogService : IFetchableResource
{
    private readonly ShipCatalogStore _shipCatalogStore;
    private readonly ShipDataReader _shipDataReader;

    public ShipCatalogService(ShipCatalogStore shipCatalogStore, ShipDataReader shipDataReader)
    {
        _shipCatalogStore = shipCatalogStore;
        _shipDataReader = shipDataReader;
    }

    public string FileName => "ships.json";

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
    /// Replace what the catalog holds with the fetched ship data in <paramref name="content"/>, when it is another version.
    /// </summary>
    /// <returns>Whether the data was another version and is now stored.</returns>
    /// <exception cref="InvalidDataException">The content is not ship data.</exception>
    public async Task<bool> ApplyAsync(Stream content, CancellationToken cancellationToken)
    {
        ShipData data = await _shipDataReader.ReadAsync(content, cancellationToken);

        string? storedVersion = await _shipCatalogStore.GetDataVersionAsync(cancellationToken);
        if (storedVersion == data.Version)
            return false;

        await _shipCatalogStore.ReplaceAsync(data, cancellationToken);

        return true;
    }
}
