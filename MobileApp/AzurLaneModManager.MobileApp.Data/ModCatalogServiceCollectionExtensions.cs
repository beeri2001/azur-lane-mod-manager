using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace AzurLaneModManager.MobileApp.Data;

public static class ModCatalogServiceCollectionExtensions
{
    /// <summary>
    /// Register the local mod catalog, stored in the SQLite file at <paramref name="databasePath"/>.
    /// </summary>
    public static IServiceCollection AddModCatalog(this IServiceCollection services, string databasePath)
    {
        services.AddDbContextFactory<ModCatalogDbContext>(ConfigureDatabase);
        services.AddSingleton<ModCatalogStore>();

        return services;

        void ConfigureDatabase(DbContextOptionsBuilder options)
        {
            options.UseSqlite($"Data Source={databasePath}");
        }
    }
}
