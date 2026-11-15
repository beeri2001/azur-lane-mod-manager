using AzurLaneModManager.Ships.Fetching;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;

namespace AzurLaneModManager.Ships.Data;

/// <summary>
/// Reads the ship catalog, and replaces it as a whole with another version of the ship data.
/// The database is created on first use (see <see cref="ShipCatalogDatabase"/>).
/// </summary>
public sealed class ShipCatalogStore
{
    private readonly ShipCatalogDatabase _database;

    public ShipCatalogStore(ShipCatalogDatabase database)
    {
        _database = database;
    }

    /// <summary>
    /// Whether the catalog holds a copy of the ship data <paramref name="version"/> that is current: read without unknown values (<see cref="ShipData.HasUnknownValues"/>).
    /// A copy with unknown values is never current, so the next copy replaces it even of the same version.
    /// </summary>
    public async Task<bool> HoldsCurrentCopyAsync(string version, CancellationToken cancellationToken)
    {
        await using ShipCatalogDbContext database = await _database.OpenAsync(cancellationToken);

        StoredDataVersion? storedVersion = await database.DataVersions.FindAsync([StoredDataVersion.OnlyId], cancellationToken);

        return storedVersion is not null && storedVersion.Version == version && !storedVersion.HasUnknownValues;
    }

    /// <summary>
    /// The version of the ship data the catalog holds, without reading the ships: empty while it holds none.
    /// </summary>
    public async Task<string> GetVersionAsync(CancellationToken cancellationToken)
    {
        await using ShipCatalogDbContext database = await _database.OpenAsync(cancellationToken);

        StoredDataVersion? storedVersion = await database.DataVersions.FindAsync([StoredDataVersion.OnlyId], cancellationToken);

        return storedVersion?.Version ?? string.Empty;
    }

    /// <summary>
    /// The ship data the catalog holds: its version (empty while it holds none), whether it had unknown values, and all ships with their skins, both ordered by id.
    /// It is read in one transaction, so it is never a mix of the data before and after a <see cref="ReplaceAsync"/>.
    /// </summary>
    public async Task<ShipData> GetDataAsync(CancellationToken cancellationToken)
    {
        await using ShipCatalogDbContext database = await _database.OpenAsync(cancellationToken);
        await using IDbContextTransaction transaction = await database.Database.BeginTransactionAsync(cancellationToken);

        StoredDataVersion? storedVersion = await database.DataVersions.FindAsync([StoredDataVersion.OnlyId], cancellationToken);
        List<Ship> ships = await QueryShips(database).ToListAsync(cancellationToken);

        return new ShipData { Version = storedVersion?.Version ?? string.Empty, HasUnknownValues = storedVersion?.HasUnknownValues ?? false, Ships = ships };
    }

    /// <summary>
    /// All ships with their skins, both ordered by id.
    /// </summary>
    public async Task<IReadOnlyList<Ship>> GetShipsAsync(CancellationToken cancellationToken)
    {
        await using ShipCatalogDbContext database = await _database.OpenAsync(cancellationToken);

        return await QueryShips(database).ToListAsync(cancellationToken);
    }

    /// <summary>
    /// Replace everything the catalog holds with <paramref name="data"/>, in one transaction: a reader sees either the data before or this data, never a mix.
    /// </summary>
    public async Task ReplaceAsync(ShipData data, CancellationToken cancellationToken)
    {
        await using ShipCatalogDbContext database = await _database.OpenAsync(cancellationToken);
        await using IDbContextTransaction transaction = await database.Database.BeginTransactionAsync(cancellationToken);

        await database.ShipSkins.ExecuteDeleteAsync(cancellationToken);
        await database.Ships.ExecuteDeleteAsync(cancellationToken);
        await database.DataVersions.ExecuteDeleteAsync(cancellationToken);

        database.Ships.AddRange(data.Ships);
        database.DataVersions.Add(new StoredDataVersion { Id = StoredDataVersion.OnlyId, Version = data.Version, HasUnknownValues = data.HasUnknownValues });
        await database.SaveChangesAsync(cancellationToken);

        await transaction.CommitAsync(cancellationToken);
    }

    private static IQueryable<Ship> QueryShips(ShipCatalogDbContext database) =>
        from ship in database.Ships
            .Include(entity => entity.Skins.OrderBy(skin => skin.Id))
            .AsNoTracking()
        orderby ship.Id
        select ship;
}
