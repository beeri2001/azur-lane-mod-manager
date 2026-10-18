using Microsoft.EntityFrameworkCore;

namespace AzurLaneModManager.DesktopApp.Data;

/// <summary>
/// The desktop app's database itself: hands out contexts and makes sure the database exists and has the right shape
/// before the first one is used. <see cref="FailedUploadStore"/> works through this.
/// </summary>
public sealed class DesktopAppDatabase
{
    /// <summary>
    /// The version of the tables. Raise it whenever the model changes shape; a database with another version is deleted
    /// and made again, empty, because there are no migrations yet (until the first release, losing the failed uploads kept
    /// by another version is fine).
    /// 1: first version, the failed uploads.
    /// </summary>
    public const int SchemaVersion = 1;

    private readonly IDbContextFactory<DesktopAppDbContext> _dbContextFactory;
    private readonly SemaphoreSlim _initializeLock = new(1, 1);
    private bool _isInitialized;

    public DesktopAppDatabase(IDbContextFactory<DesktopAppDbContext> dbContextFactory)
    {
        _dbContextFactory = dbContextFactory;
    }

    /// <summary>
    /// A new context, to be disposed by the caller. The first call creates the database when it is new.
    /// </summary>
    public async Task<DesktopAppDbContext> OpenAsync(CancellationToken cancellationToken)
    {
        DesktopAppDbContext database = await _dbContextFactory.CreateDbContextAsync(cancellationToken);

        if (_isInitialized)
            return database;

        await _initializeLock.WaitAsync(cancellationToken);
        try
        {
            if (!_isInitialized)
            {
                await InitializeDatabaseAsync(database, cancellationToken);
                _isInitialized = true;
            }
        }
        finally
        {
            _initializeLock.Release();
        }

        return database;
    }

    // Creates the tables when the database is new, and starts again from an empty one made by another version of the
    // schema.
    private static async Task InitializeDatabaseAsync(DesktopAppDbContext database, CancellationToken cancellationToken)
    {
        (bool hasTables, long version) = await ReadSchemaStateAsync(database, cancellationToken);

        if (hasTables && version == SchemaVersion)
        {
            await EnableWalModeAsync(database, cancellationToken);

            return;
        }

        if (hasTables)
            await database.Database.EnsureDeletedAsync(cancellationToken);

        await database.Database.EnsureCreatedAsync(cancellationToken);
        await database.Database.ExecuteSqlRawAsync($"PRAGMA user_version = {SchemaVersion}", cancellationToken);
        await EnableWalModeAsync(database, cancellationToken);
    }

    // WAL is stored in the database file itself, so this only has any effect the first time; it lets a writer and a
    // reader work without blocking each other.
    private static Task EnableWalModeAsync(DesktopAppDbContext database, CancellationToken cancellationToken) =>
        database.Database.ExecuteSqlRawAsync("PRAGMA journal_mode = 'wal'", cancellationToken);

    private static async Task<(bool HasTables, long Version)> ReadSchemaStateAsync(DesktopAppDbContext database, CancellationToken cancellationToken)
    {
        System.Data.Common.DbConnection connection = database.Database.GetDbConnection();
        await connection.OpenAsync(cancellationToken);

        try
        {
            long tableCount = await ReadNumberAsync("SELECT COUNT(*) FROM sqlite_master WHERE type = 'table'");
            long version = await ReadNumberAsync("PRAGMA user_version");

            return (tableCount > 0, version);
        }
        finally
        {
            await connection.CloseAsync();
        }

        async Task<long> ReadNumberAsync(string sql)
        {
            await using System.Data.Common.DbCommand command = connection.CreateCommand();
            command.CommandText = sql;

            return Convert.ToInt64(await command.ExecuteScalarAsync(cancellationToken));
        }
    }
}
