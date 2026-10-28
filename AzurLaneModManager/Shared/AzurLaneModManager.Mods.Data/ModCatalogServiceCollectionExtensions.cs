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
            // WAL mode (turned on once, see SqliteDatabase) lets a writer and a reader work without blocking each
            // other. Two writers that do still collide (ModInstaller lets an install/uninstall and VerifyInstalledAsync
            // write at the same time) need no setting here: Microsoft.Data.Sqlite retries a busy or locked database on
            // its own until the command timeout ("Default Timeout", 30 seconds unless set) runs out.
            // Split queries: in one query, a mod's lists are joined side by side, which returns a row for every
            // combination of their entries. A read then runs several queries, so it uses a transaction (see
            // ModCatalogDatabase.OpenForReadingAsync) to have them all see the same catalog.
            options.UseSqlite($"Data Source={databasePath}", sqlite => sqlite.UseQuerySplittingBehavior(QuerySplittingBehavior.SplitQuery));
        }
    }
}
