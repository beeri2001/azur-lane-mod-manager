using AzurLaneModManager.Ships.Skins;
using Microsoft.EntityFrameworkCore;

namespace AzurLaneModManager.Ships.Data;

/// <summary>
/// The ship catalog database: the game's ships and their skins, and which version of the ship data they are.
/// Maps the models in Ships to SQLite tables; each entity's mapping is in its own class in the Configurations directory.
/// </summary>
public class ShipCatalogDbContext : DbContext
{
    public DbSet<Ship> Ships => Set<Ship>();

    public DbSet<ShipSkin> ShipSkins => Set<ShipSkin>();

    internal DbSet<StoredDataVersion> DataVersions => Set<StoredDataVersion>();

    public ShipCatalogDbContext(DbContextOptions<ShipCatalogDbContext> options)
        : base(options)
    {
    }

    protected override void OnModelCreating(ModelBuilder modelBuilder) =>
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(ShipCatalogDbContext).Assembly);
}
