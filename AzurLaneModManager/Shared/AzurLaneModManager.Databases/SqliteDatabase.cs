using System.Data.Common;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;

namespace AzurLaneModManager.Databases;

/// <summary>
/// One SQLite database: hands out contexts and makes sure, before the first one is used, that the file is this kind of
/// database (<see cref="DatabaseSchema"/>) with tables of the right version. A new or empty file gets the tables and is
/// marked as this kind. A file of another kind is never touched: opening it fails, so a setting that points at the wrong
/// file cannot cost that file. A file of this kind with another version is recreated empty, or refused, as the
/// database chooses: recreating suits a copy that is filled again from elsewhere, refusing the source of truth.
/// </summary>
public abstract class SqliteDatabase<TContext> where TContext : DbContext
{
    private readonly IDbContextFactory<TContext> _dbContextFactory;
    private readonly DatabaseSchema _schema;
    private readonly bool _recreateWhenSchemaChanges;
    private readonly SemaphoreSlim _initializeLock = new SemaphoreSlim(1, 1);
    private bool _isInitialized;

    protected SqliteDatabase(IDbContextFactory<TContext> dbContextFactory, DatabaseSchema schema, bool recreateWhenSchemaChanges)
    {
        _dbContextFactory = dbContextFactory;
        _schema = schema;
        _recreateWhenSchemaChanges = recreateWhenSchemaChanges;
    }

    /// <summary>
    /// A new context, to be disposed by the caller. The first call creates the database when it is new.
    /// </summary>
    /// <exception cref="InvalidOperationException">
    /// The file is another kind of database, or one of this kind with other tables that may not be recreated.
    /// </exception>
    public async Task<TContext> OpenAsync(CancellationToken cancellationToken)
    {
        TContext database = await _dbContextFactory.CreateDbContextAsync(cancellationToken);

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
        catch
        {
            await database.DisposeAsync();
            throw;
        }
        finally
        {
            _initializeLock.Release();
        }

        return database;
    }

    /// <summary>
    /// A new context for reading only, to be disposed by the caller. All its queries, also the several a split query
    /// runs, see the database as it was at its first one, and it takes no write lock, so a writer is not held up.
    /// </summary>
    /// <exception cref="InvalidOperationException">
    /// The file is another kind of database, or one of this kind with other tables that may not be recreated.
    /// </exception>
    public async Task<TContext> OpenForReadingAsync(CancellationToken cancellationToken)
    {
        TContext database = await OpenAsync(cancellationToken);
        try
        {
            // EF Core's own transactions on SQLite start with BEGIN IMMEDIATE, which takes the write lock; a deferred one
            // takes nothing until its first query, and with WAL that query fixes what all later ones see. Disposing the
            // context closes the connection, which ends the transaction.
            await database.Database.OpenConnectionAsync(cancellationToken);
            SqliteConnection connection = (SqliteConnection)database.Database.GetDbConnection();
            SqliteTransaction transaction = connection.BeginTransaction(deferred: true);
            await database.Database.UseTransactionAsync(transaction, cancellationToken);
        }
        catch
        {
            await database.DisposeAsync();
            throw;
        }

        return database;
    }

    private async Task InitializeDatabaseAsync(TContext database, CancellationToken cancellationToken)
    {
        (bool hasTables, long applicationId, long version) = await ReadHeaderAsync(database, cancellationToken);

        if (!hasTables)
        {
            await CreateAsync(database, cancellationToken);
            return;
        }

        // A file created before the kinds were marked carries no application id: it counts as this kind only when its
        // version is this one's, and is marked then.
        bool isUnmarked = applicationId == 0;
        if (applicationId != _schema.ApplicationId && !(isUnmarked && version == _schema.Version))
            throw new InvalidOperationException($"The file at {database.Database.GetDbConnection().DataSource} is not the {_schema.Name} database, so it is left as it is. Point the setting at another file.");

        if (version == _schema.Version)
        {
            if (isUnmarked)
                await MarkAsync(database, cancellationToken);

            await EnableWalModeAsync(database, cancellationToken);
            return;
        }

        if (!_recreateWhenSchemaChanges)
            throw new InvalidOperationException($"The {_schema.Name} database has version {version}, but this build needs version {_schema.Version}. There are no migrations yet, so the database has to be recreated: delete it and fill it again.");

        await database.Database.EnsureDeletedAsync(cancellationToken);
        await CreateAsync(database, cancellationToken);
    }

    private async Task CreateAsync(TContext database, CancellationToken cancellationToken)
    {
        await database.Database.EnsureCreatedAsync(cancellationToken);
        await MarkAsync(database, cancellationToken);
        await EnableWalModeAsync(database, cancellationToken);
    }

    // A pragma takes no parameters; both values are numbers this code owns, so they are written into the statement.
    private Task MarkAsync(TContext database, CancellationToken cancellationToken)
    {
        string statement = $"PRAGMA application_id = {_schema.ApplicationId}; PRAGMA user_version = {_schema.Version};";
        return database.Database.ExecuteSqlRawAsync(statement, cancellationToken);
    }

    // WAL is stored in the database file itself, so this only has any effect the first time - but PRAGMA journal_mode
    // is only honored on a real connection to the file, so it still has to run whenever the database is opened. It lets
    // a writer and a reader work without blocking each other.
    private static Task EnableWalModeAsync(TContext database, CancellationToken cancellationToken) =>
        database.Database.ExecuteSqlRawAsync("PRAGMA journal_mode = 'wal'", cancellationToken);

    private static async Task<(bool HasTables, long ApplicationId, long Version)> ReadHeaderAsync(TContext database, CancellationToken cancellationToken)
    {
        DbConnection connection = database.Database.GetDbConnection();
        await connection.OpenAsync(cancellationToken);

        try
        {
            long tableCount = await ReadNumberAsync("SELECT COUNT(*) FROM sqlite_master WHERE type = 'table'");
            long applicationId = await ReadNumberAsync("PRAGMA application_id");
            long version = await ReadNumberAsync("PRAGMA user_version");

            return (tableCount > 0, applicationId, version);
        }
        finally
        {
            await connection.CloseAsync();
        }

        async Task<long> ReadNumberAsync(string sql)
        {
            await using DbCommand command = connection.CreateCommand();
            command.CommandText = sql;

            return Convert.ToInt64(await command.ExecuteScalarAsync(cancellationToken));
        }
    }
}
