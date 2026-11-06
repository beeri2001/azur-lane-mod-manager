using System.Data.Common;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using Microsoft.EntityFrameworkCore.Storage;

namespace AzurLaneModManager.Databases;

/// <summary>
/// One SQLite database: hands out contexts and makes sure, before the first one is used, that the file is this kind of database (<see cref="DatabaseSchema"/>) with
///  the tables this build needs.
/// A new or empty file gets the tables and is marked as this kind.
/// A file of another kind is never touched: opening it fails, so a setting that points at the wrong file cannot cost that file.
/// A file of this kind with other tables is recreated empty or migrated, as the database chooses (<see cref="SchemaChangeHandling"/>).
/// A migrated database adopts a file created before its migrations as having had the first one, when it has the version that migration starts from
///  (<see cref="DatabaseSchema.Version"/>); it refuses an older one, and one with migrations this build does not know.
/// Before it migrates a file, it copies it to "<i>file</i>.bak" next to it.
/// </summary>
public abstract class SqliteDatabase<TContext> where TContext : DbContext
{
    private readonly IDbContextFactory<TContext> _dbContextFactory;
    private readonly DatabaseSchema _schema;
    private readonly SchemaChangeHandling _schemaChangeHandling;
    private readonly SemaphoreSlim _initializeLock = new SemaphoreSlim(1, 1);
    private bool _isInitialized;

    protected SqliteDatabase(IDbContextFactory<TContext> dbContextFactory, DatabaseSchema schema, SchemaChangeHandling schemaChangeHandling)
    {
        _dbContextFactory = dbContextFactory;
        _schema = schema;
        _schemaChangeHandling = schemaChangeHandling;
    }

    /// <summary>
    /// A new context, to be disposed by the caller.
    /// The first call creates the database when it is new.
    /// </summary>
    /// <exception cref="DatabaseRefusedException">
    /// The file is another kind of database, or one of this kind that its migrations cannot bring up to date.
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
    /// A new context for reading only, to be disposed by the caller.
    /// All its queries, also the several a split query runs, see the database as it was at its first one, and it takes no write lock, so a writer is not held up.
    /// </summary>
    /// <exception cref="DatabaseRefusedException">
    /// The file is another kind of database, or one of this kind that its migrations cannot bring up to date.
    /// </exception>
    public async Task<TContext> OpenForReadingAsync(CancellationToken cancellationToken)
    {
        TContext database = await OpenAsync(cancellationToken);
        try
        {
            // EF Core's own transactions on SQLite start with BEGIN IMMEDIATE, which takes the write lock; a deferred one takes nothing until its first query, and with WAL
            //  that query fixes what all later ones see.
            // Disposing the context closes the connection, which ends the transaction.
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

    /// <summary>
    /// Why the file is refused, or null when it opens; the first call creates or migrates it, as <see cref="OpenAsync"/> does.
    /// </summary>
    public async Task<DatabaseRefusal?> CheckAsync(CancellationToken cancellationToken)
    {
        try
        {
            await using TContext database = await OpenAsync(cancellationToken);

            return null;
        }
        catch (DatabaseRefusedException exception)
        {
            return exception.Refusal;
        }
    }

    private async Task InitializeDatabaseAsync(TContext database, CancellationToken cancellationToken)
    {
        (bool hasTables, bool hasMigrationHistory, long applicationId, long version) = await ReadHeaderAsync(database, cancellationToken);

        if (!hasTables)
        {
            await CreateAsync(database, cancellationToken);
            return;
        }

        if (applicationId != _schema.ApplicationId)
            throw new DatabaseRefusedException(DatabaseRefusal.OtherKindOfDatabase, $"The file at {database.Database.GetDbConnection().DataSource} is not the {_schema.Name} database, so it is left as it is. Point the setting at another file.");

        if (_schemaChangeHandling == SchemaChangeHandling.Migrate)
        {
            await MigrateAsync(database, hasMigrationHistory, version, cancellationToken);
            await EnableWalModeAsync(database, cancellationToken);
            return;
        }

        if (version == _schema.Version)
        {
            await EnableWalModeAsync(database, cancellationToken);
            return;
        }

        await database.Database.EnsureDeletedAsync(cancellationToken);
        await CreateAsync(database, cancellationToken);
    }

    private async Task CreateAsync(TContext database, CancellationToken cancellationToken)
    {
        if (_schemaChangeHandling == SchemaChangeHandling.Migrate)
            await database.Database.MigrateAsync(cancellationToken);
        else
            await database.Database.EnsureCreatedAsync(cancellationToken);

        await MarkAsync(database, cancellationToken);
        await EnableWalModeAsync(database, cancellationToken);
    }

    // Before anything changes, the file is copied next to itself (see BackUpAsync); a file that is up to date is left alone.
    private async Task MigrateAsync(TContext database, bool hasMigrationHistory, long version, CancellationToken cancellationToken)
    {
        if (!hasMigrationHistory && version != _schema.Version)
            throw new DatabaseRefusedException(DatabaseRefusal.OlderThanMigrations, $"The {_schema.Name} database has version {version}, which is older than the migrations this build has, so it is left as it is. Delete it and fill it again.");

        // Without a history table nothing counts as applied, so every migration is pending, the first one included.
        HashSet<string> appliedMigrations = (await database.Database.GetAppliedMigrationsAsync(cancellationToken)).ToHashSet();
        HashSet<string> knownMigrations = database.Database.GetMigrations().ToHashSet();
        IEnumerable<string> unknownMigrationQuery =
            from migration in appliedMigrations
            where !knownMigrations.Contains(migration)
            select migration;

        List<string> unknownMigrations = unknownMigrationQuery.ToList();
        if (unknownMigrations.Count > 0)
            throw new DatabaseRefusedException(DatabaseRefusal.MigratedByNewerBuild, $"The {_schema.Name} database was migrated by a newer build ({string.Join(", ", unknownMigrations)}), so it is left as it is. Use that build or a newer one.");

        if (appliedMigrations.SetEquals(knownMigrations))
            return;

        await BackUpAsync(database, cancellationToken);

        if (!hasMigrationHistory)
            await AdoptAsync(database, cancellationToken);

        await database.Database.MigrateAsync(cancellationToken);
    }

    // A migration on SQLite can take several transactions, so one that is cut off (the app killed, the power gone) can leave the tables half changed; a migration can
    //  also lose data it should have kept.
    // The copy, "<file>.bak" next to the database, lets either be undone by hand; it replaces the copy of an earlier migration.
    // SQLite's backup copies what the file's write-ahead log holds too, which a copy of the file alone would miss.
    private static async Task BackUpAsync(TContext database, CancellationToken cancellationToken)
    {
        SqliteConnection connection = (SqliteConnection)database.Database.GetDbConnection();
        await database.Database.OpenConnectionAsync(cancellationToken);

        try
        {
            await using SqliteConnection backup = new SqliteConnection($"Data Source={connection.DataSource}.bak;Pooling=False");
            await backup.OpenAsync(cancellationToken);
            connection.BackupDatabase(backup);
        }
        finally
        {
            await database.Database.CloseConnectionAsync();
        }
    }

    // A file created before the migrations has exactly the tables of the first one, so it is recorded as having had it; the later ones then run on it as usual.
    // The history table and its row are written in one transaction: a history without the row would make the first migration create tables that are already there.
    private static async Task AdoptAsync(TContext database, CancellationToken cancellationToken)
    {
        IHistoryRepository history = database.GetService<IHistoryRepository>();
        HistoryRow firstMigration = new HistoryRow(database.Database.GetMigrations().First(), ProductInfo.GetVersion());
        string script = history.GetCreateIfNotExistsScript() + history.GetInsertScript(firstMigration);

        await using IDbContextTransaction transaction = await database.Database.BeginTransactionAsync(cancellationToken);
        await database.Database.ExecuteSqlRawAsync(script, cancellationToken);
        await transaction.CommitAsync(cancellationToken);
    }

    // A pragma takes no parameters; both values are numbers this code owns, so they are written into the statement.
    private Task MarkAsync(TContext database, CancellationToken cancellationToken)
    {
        string statement = $"PRAGMA application_id = {_schema.ApplicationId}; PRAGMA user_version = {_schema.Version};";
        return database.Database.ExecuteSqlRawAsync(statement, cancellationToken);
    }

    // WAL is stored in the database file itself, so this only has any effect the first time - but PRAGMA journal_mode is only honored on a real connection to the
    //  file, so it still has to run whenever the database is opened.
    // It lets a writer and a reader work without blocking each other.
    private static Task EnableWalModeAsync(TContext database, CancellationToken cancellationToken) =>
        database.Database.ExecuteSqlRawAsync("PRAGMA journal_mode = 'wal'", cancellationToken);

    private static async Task<(bool HasTables, bool HasMigrationHistory, long ApplicationId, long Version)> ReadHeaderAsync(TContext database, CancellationToken cancellationToken)
    {
        DbConnection connection = database.Database.GetDbConnection();
        await connection.OpenAsync(cancellationToken);

        try
        {
            long tableCount = await ReadNumberAsync("SELECT COUNT(*) FROM sqlite_master WHERE type = 'table'");
            long historyTableCount = await ReadNumberAsync($"SELECT COUNT(*) FROM sqlite_master WHERE type = 'table' AND name = '{HistoryRepository.DefaultTableName}'");
            long applicationId = await ReadNumberAsync("PRAGMA application_id");
            long version = await ReadNumberAsync("PRAGMA user_version");

            return (tableCount > 0, historyTableCount > 0, applicationId, version);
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
