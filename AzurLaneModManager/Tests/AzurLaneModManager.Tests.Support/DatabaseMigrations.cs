using AzurLaneModManager.Databases;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

namespace AzurLaneModManager.Tests.Support;

/// <summary>
/// Database files as the tests of a migrated database need them, opened without pooling, so nothing keeps a file open afterwards.
/// The context is created through its constructor that takes only its options, as every context of the apps has.
/// </summary>
public static class DatabaseMigrations
{
    /// <summary>
    /// Create the file at <paramref name="databasePath"/> as a build before the migrations did: the tables of the first migration, no migration history, and the
    ///  header of <paramref name="schema"/>.
    /// </summary>
    public static async Task CreateBeforeMigrationsAsync<TContext>(string databasePath, DatabaseSchema schema, CancellationToken cancellationToken) where TContext : DbContext
    {
        await using TContext database = Open<TContext>(databasePath);

        string firstMigration = database.Database.GetMigrations().First();
        await database.GetService<IMigrator>().MigrateAsync(firstMigration, cancellationToken);

        string statement = $"DROP TABLE \"{HistoryRepository.DefaultTableName}\"; DROP TABLE IF EXISTS \"__EFMigrationsLock\"; PRAGMA application_id = {schema.ApplicationId}; PRAGMA user_version = {schema.Version};";
        await database.Database.ExecuteSqlRawAsync(statement, cancellationToken);
    }

    /// <summary>
    /// The migrations of this build that the file at <paramref name="databasePath"/> has not had yet.
    /// </summary>
    public static async Task<IReadOnlyList<string>> GetPendingMigrationsAsync<TContext>(string databasePath, CancellationToken cancellationToken) where TContext : DbContext
    {
        await using TContext database = Open<TContext>(databasePath);

        IEnumerable<string> pendingMigrations = await database.Database.GetPendingMigrationsAsync(cancellationToken);
        return pendingMigrations.ToList();
    }

    /// <summary>
    /// Whether the context's model differs from the one its last migration recorded, which means a migration is missing.
    /// Nothing is opened or written.
    /// </summary>
    public static bool HasModelChangesWithoutAMigration<TContext>() where TContext : DbContext
    {
        using TContext database = Open<TContext>(":memory:");

        return database.Database.HasPendingModelChanges();
    }

    private static TContext Open<TContext>(string databasePath) where TContext : DbContext
    {
        DbContextOptions<TContext> options = new DbContextOptionsBuilder<TContext>()
            .UseSqlite($"Data Source={databasePath};Pooling=False")
            .Options;

        return (TContext)Activator.CreateInstance(typeof(TContext), options)!;
    }
}
