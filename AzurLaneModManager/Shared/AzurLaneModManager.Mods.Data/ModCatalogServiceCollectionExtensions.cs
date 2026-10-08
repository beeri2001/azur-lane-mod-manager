using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace AzurLaneModManager.Mods.Data;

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
            // WAL mode (turned on once, see ModCatalogDatabase) lets a writer and a reader work without blocking each
            // other. Two writers that do still collide (ModInstaller lets an install/uninstall and VerifyInstalledAsync
            // write at the same time) need no setting here: Microsoft.Data.Sqlite retries a busy or locked database on
            // its own until the command timeout ("Default Timeout", 30 seconds unless set) runs out.
            options.UseSqlite($"Data Source={databasePath}");
        }
    }
}
