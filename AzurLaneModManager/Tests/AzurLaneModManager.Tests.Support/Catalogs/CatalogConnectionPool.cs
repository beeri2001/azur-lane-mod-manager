using AzurLaneModManager.Mods.Data;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace AzurLaneModManager.Tests.Support.Catalogs;

/// <summary>
/// Closes the pooled connections to one test's database, so its file can be deleted (Windows cannot delete an open file).
/// Never <see cref="SqliteConnection.ClearAllPools"/>: that also closes the connections of the tests running at the same time, and pruning a pool while it is in
///  use can throw (dotnet/efcore#38854).
/// </summary>
public static class CatalogConnectionPool
{
    /// <summary>
    /// Clears the pool of the catalog database these services use, before they are disposed.
    /// </summary>
    public static void Clear(IServiceProvider services) =>
        Clear<ModCatalogDbContext>(services);

    /// <summary>
    /// Clears the pool of the database of <typeparamref name="TContext"/> these services use, before they are disposed.
    /// </summary>
    public static void Clear<TContext>(IServiceProvider services) where TContext : DbContext
    {
        // The pool belongs to the exact connection string, so it is taken from the app's own setup, not written again here.
        IDbContextFactory<TContext> factory = services.GetRequiredService<IDbContextFactory<TContext>>();
        using TContext database = factory.CreateDbContext();

        SqliteConnection.ClearPool((SqliteConnection)database.Database.GetDbConnection());
    }
}
