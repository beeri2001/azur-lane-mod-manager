using AzurLaneModManager.Api.FetchableResources;
using AzurLaneModManager.ApiContract.Updates;
using AzurLaneModManager.FetchableResources.Reading;
using AzurLaneModManager.Ships.Data;
using AzurLaneModManager.Ships.Fetching;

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

    public string FileName => FetchableResourceNames.Ships;

    public Task<string> GetVersionAsync(CancellationToken cancellationToken) =>
        _shipCatalogStore.GetVersionAsync(cancellationToken);

    /// <summary>
    /// The ship data the catalog holds: its version (empty before the first fetch), whether it had unknown values, and every ship with its skins.
    /// </summary>
    public Task<ShipData> GetAsync(CancellationToken cancellationToken) =>
        _shipCatalogStore.GetDataAsync(cancellationToken);

    /// <summary>
    /// Replace what the catalog holds with the fetched ship data in <paramref name="content"/>, unless it holds a current copy of that version
    ///  (<see cref="ShipCatalogStore.HoldsCurrentCopyAsync"/>).
    /// </summary>
    /// <returns>Whether the data is now stored.</returns>
    /// <exception cref="InvalidDataException">The content is not ship data.</exception>
    /// <exception cref="FetchableResourceTooNewException">The content is ship data of a newer format than this build reads.</exception>
    public async Task<bool> ApplyAsync(Stream content, CancellationToken cancellationToken)
    {
        ShipData data;
        try
        {
            data = await _shipDataReader.ReadAsync(content, cancellationToken);
        }
        catch (FetchableResourceFormatTooNewException exception)
        {
            throw new FetchableResourceTooNewException(FileName, exception);
        }

        if (await _shipCatalogStore.HoldsCurrentCopyAsync(data.Version, cancellationToken))
            return false;

        await _shipCatalogStore.ReplaceAsync(data, cancellationToken);

        return true;
    }
}
