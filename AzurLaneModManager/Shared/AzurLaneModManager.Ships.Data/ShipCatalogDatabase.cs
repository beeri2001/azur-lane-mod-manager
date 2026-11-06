using AzurLaneModManager.Databases;
using Microsoft.EntityFrameworkCore;

namespace AzurLaneModManager.Ships.Data;

/// <summary>
/// The ship catalog database itself (<see cref="DatabaseSchemas.ShipCatalog"/>): hands out contexts and makes sure the database exists and has the right shape
///  before the first one is used.
/// A database of another version is started anew: the catalog is only a copy of ship data that is kept elsewhere.
/// </summary>
public sealed class ShipCatalogDatabase : SqliteDatabase<ShipCatalogDbContext>
{
    public ShipCatalogDatabase(IDbContextFactory<ShipCatalogDbContext> dbContextFactory)
        : base(dbContextFactory, DatabaseSchemas.ShipCatalog, recreateWhenSchemaChanges: true)
    {
    }
}
