using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace AzurLaneModManager.Ships.Data;

public static class ShipCatalogServiceCollectionExtensions
{
    /// <summary>
    /// Register the ship catalog, stored in the SQLite file at <paramref name="databasePath"/>.
    /// </summary>
    public static IServiceCollection AddShipCatalog(this IServiceCollection services, string databasePath)
    {
        services.AddDbContextFactory<ShipCatalogDbContext>(ConfigureDatabase);
        services.AddSingleton<ShipCatalogDatabase>();
        services.AddSingleton<ShipCatalogStore>();

        return services;

        void ConfigureDatabase(DbContextOptionsBuilder options) =>
            options.UseSqlite($"Data Source={databasePath}");
    }
}
