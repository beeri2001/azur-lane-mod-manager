using AzurLaneModManager.Ships;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;

namespace AzurLaneModManager.Ships.Data;

/// <summary>
/// Reads the ship catalog, and replaces it as a whole with another version of the ship data. The database is created on
/// first use (see <see cref="ShipCatalogDatabase"/>).
/// </summary>
public sealed class ShipCatalogStore
{
    private readonly ShipCatalogDatabase _database;

    public ShipCatalogStore(ShipCatalogDatabase database)
    {
        _database = database;
    }

    /// <summary>
    /// The version of the ship data the catalog holds, or null while it holds none.
    /// </summary>
    public async Task<string?> GetDataVersionAsync(CancellationToken cancellationToken)
    {
        await using ShipCatalogDbContext database = await _database.OpenAsync(cancellationToken);

        StoredDataVersion? storedVersion = await database.DataVersions.FindAsync([StoredDataVersion.OnlyId], cancellationToken);

        return storedVersion?.Version;
    }

    /// <summary>
    /// All ships with their skins, both ordered by id.
    /// </summary>
    public async Task<IReadOnlyList<Ship>> GetShipsAsync(CancellationToken cancellationToken)
    {
        await using ShipCatalogDbContext database = await _database.OpenAsync(cancellationToken);

        IQueryable<Ship> query =
            from ship in database.Ships
                .Include(entity => entity.Skins.OrderBy(skin => skin.Id))
                .AsNoTracking()
            orderby ship.Id
            select ship;

        return await query.ToListAsync(cancellationToken);
    }

    /// <summary>
    /// Replace everything the catalog holds with <paramref name="data"/>, in one transaction: a reader sees either the
    /// data before or this data, never a mix.
    /// </summary>
    public async Task ReplaceAsync(ShipData data, CancellationToken cancellationToken)
    {
        await using ShipCatalogDbContext database = await _database.OpenAsync(cancellationToken);
        await using IDbContextTransaction transaction = await database.Database.BeginTransactionAsync(cancellationToken);

        await database.ShipSkins.ExecuteDeleteAsync(cancellationToken);
        await database.Ships.ExecuteDeleteAsync(cancellationToken);
        await database.DataVersions.ExecuteDeleteAsync(cancellationToken);

        database.Ships.AddRange(data.Ships);
        database.DataVersions.Add(new StoredDataVersion { Id = StoredDataVersion.OnlyId, Version = data.Version });
        await database.SaveChangesAsync(cancellationToken);

        await transaction.CommitAsync(cancellationToken);
    }
}
