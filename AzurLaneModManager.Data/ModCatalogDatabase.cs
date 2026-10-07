using AzurLaneModManager.Core.Mods;
using Microsoft.EntityFrameworkCore;

namespace AzurLaneModManager.Data;

/// <summary>
/// The catalog database itself: hands out contexts and makes sure the database exists and has the right shape before the first
/// one is used. <see cref="ModCatalogStore"/> (the mods) and <see cref="ModDraftStore"/> (the drafts) both work through this.
/// </summary>
public sealed class ModCatalogDatabase
{
    /// <summary>
    /// The version of the tables. Raise it whenever the model changes shape; a database with another version is
    /// recreated or refused (see <see cref="ModCatalogOptions"/>), because there are no migrations yet.
    /// 1: first version. 2: added the mod's <see cref="ModMetadata.SubCategory"/>. 3: the drafts tables, and
    /// <see cref="ModMetadata"/> as the base of <see cref="Mod"/> and <see cref="ModDraft"/> (the mod columns did not
    /// change, but the model did). 4: removed the install state's DesiredInstalled (dead: nothing ever read it once install
    /// state became phone-only).
    /// </summary>
    public const int SchemaVersion = 4;

    private readonly IDbContextFactory<ModCatalogDbContext> _dbContextFactory;
    private readonly ModCatalogOptions _options;
    private readonly SemaphoreSlim _initializeLock = new(1, 1);
    private bool _isInitialized;

    public ModCatalogDatabase(IDbContextFactory<ModCatalogDbContext> dbContextFactory, ModCatalogOptions options)
    {
        _dbContextFactory = dbContextFactory;
        _options = options;
    }

    /// <summary>
    /// A new context, to be disposed by the caller. The first call creates the database when it is new.
    /// </summary>
    public async Task<ModCatalogDbContext> OpenAsync(CancellationToken cancellationToken)
    {
        ModCatalogDbContext database = await _dbContextFactory.CreateDbContextAsync(cancellationToken);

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

    // Creates the tables when the database is new, and deals with a database made by another version of the schema.
    private async Task InitializeDatabaseAsync(ModCatalogDbContext database, CancellationToken cancellationToken)
    {
        (bool hasTables, long version) = await ReadSchemaStateAsync(database, cancellationToken);

        if (hasTables && version == SchemaVersion)
        {
            await EnableWalModeAsync(database, cancellationToken);

            return;
        }

        if (hasTables)
        {
            if (!_options.RecreateWhenSchemaChanges)
                throw new InvalidOperationException($"The catalog database has schema version {version}, but this build needs version {SchemaVersion}. There are no migrations yet, so the database has to be recreated: delete it and import again.");

            await database.Database.EnsureDeletedAsync(cancellationToken);
        }

        await database.Database.EnsureCreatedAsync(cancellationToken);
        await database.Database.ExecuteSqlRawAsync($"PRAGMA user_version = {SchemaVersion}", cancellationToken);
        await EnableWalModeAsync(database, cancellationToken);
    }

    // WAL is stored in the database file itself, so this only has any effect the first time - but PRAGMA journal_mode
    // is only honored on a real connection to the file, so it still has to run through every fresh install/import.
    private static Task EnableWalModeAsync(ModCatalogDbContext database, CancellationToken cancellationToken) =>
        database.Database.ExecuteSqlRawAsync("PRAGMA journal_mode = 'wal'", cancellationToken);

    private static async Task<(bool HasTables, long Version)> ReadSchemaStateAsync(ModCatalogDbContext database, CancellationToken cancellationToken)
    {
        System.Data.Common.DbConnection connection = database.Database.GetDbConnection();
        await connection.OpenAsync(cancellationToken);

        try
        {
            long tableCount = await ReadNumberAsync("SELECT COUNT(*) FROM sqlite_master WHERE type = 'table' AND name = 'Mods'");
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
