using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace AzurLaneModManager.Data;

public static class ModCatalogServiceCollectionExtensions
{
    /// <summary>
    /// Register the mod catalog, stored in the SQLite file at <paramref name="databasePath"/>. See
    /// <see cref="ModCatalogOptions.RecreateWhenSchemaChanges"/> for <paramref name="recreateWhenSchemaChanges"/>.
    /// </summary>
    public static IServiceCollection AddModCatalog(this IServiceCollection services, string databasePath, bool recreateWhenSchemaChanges = false)
    {
        services.AddSingleton(new ModCatalogOptions(recreateWhenSchemaChanges));
        services.AddDbContextFactory<ModCatalogDbContext>(ConfigureDatabase);
        services.AddSingleton<ModCatalogDatabase>();
        services.AddSingleton<ModCatalogStore>();
        services.AddSingleton<ModDraftStore>();

        return services;

        void ConfigureDatabase(DbContextOptionsBuilder options)
        {
            options.UseSqlite($"Data Source={databasePath}");
        }
    }
}
