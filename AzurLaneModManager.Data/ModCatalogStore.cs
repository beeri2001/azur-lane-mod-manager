using AzurLaneModManager.Core.Mods;
using Microsoft.EntityFrameworkCore;

namespace AzurLaneModManager.Data;

/// <summary>
/// Reads and writes the mod catalog. Creates the database on first use.
/// </summary>
public sealed class ModCatalogStore
{
    /// <summary>
    /// The version of the tables. Raise it whenever the model changes shape; a database with another version is
    /// recreated or refused (see <see cref="ModCatalogOptions"/>), because there are no migrations yet.
    /// 1: first version. 2: added <c>Mod.SubCategory</c>.
    /// </summary>
    public const int SchemaVersion = 2;

    private readonly IDbContextFactory<ModCatalogDbContext> _dbContextFactory;
    private readonly ModCatalogOptions _options;
    private readonly SemaphoreSlim _initializeLock = new(1, 1);
    private bool _isInitialized;

    public ModCatalogStore(IDbContextFactory<ModCatalogDbContext> dbContextFactory, ModCatalogOptions options)
    {
        _dbContextFactory = dbContextFactory;
        _options = options;
    }

    /// <summary>
    /// All mods with their files and install state, ordered by name.
    /// </summary>
    public async Task<IReadOnlyList<Mod>> GetModsAsync(CancellationToken cancellationToken = default)
    {
        await using ModCatalogDbContext database = await GetDatabaseAsync(cancellationToken);

        return await database.Mods
            .Include(mod => mod.Files)
            .Include(mod => mod.InstallState)
            .AsNoTracking()
            .OrderBy(mod => mod.Name)
            .ToListAsync(cancellationToken);
    }

    public async Task<int> CountModsAsync(CancellationToken cancellationToken = default)
    {
        await using ModCatalogDbContext database = await GetDatabaseAsync(cancellationToken);

        return await database.Mods.CountAsync(cancellationToken);
    }

    /// <summary>
    /// One mod with its files and install state, or null when there is no mod with that id.
    /// </summary>
    public async Task<Mod?> GetModAsync(Guid modId, CancellationToken cancellationToken = default)
    {
        await using ModCatalogDbContext database = await GetDatabaseAsync(cancellationToken);

        return await database.Mods
            .Include(mod => mod.Files)
            .Include(mod => mod.InstallState)
            .AsNoTracking()
            .FirstOrDefaultAsync(mod => mod.Id == modId, cancellationToken);
    }

    /// <summary>
    /// One file of a mod, or null when the mod has no file with that id.
    /// </summary>
    public async Task<ModFile?> FindFileAsync(Guid modId, Guid fileId, CancellationToken cancellationToken = default)
    {
        await using ModCatalogDbContext database = await GetDatabaseAsync(cancellationToken);

        return await database.ModFiles
            .AsNoTracking()
            .FirstOrDefaultAsync(file => file.ModId == modId && file.Id == fileId, cancellationToken);
    }

    /// <summary>
    /// Remove the mod with this name, with its files and install state. Returns the removed mod (so its stored files
    /// can be deleted too), or null when there is no mod with that name.
    /// </summary>
    public async Task<Mod?> RemoveModAsync(string name, CancellationToken cancellationToken = default)
    {
        await using ModCatalogDbContext database = await GetDatabaseAsync(cancellationToken);

        Mod? mod = await database.Mods
            .Include(entity => entity.Files)
            .FirstOrDefaultAsync(entity => entity.Name == name, cancellationToken);

        if (mod is null)
            return null;

        database.Mods.Remove(mod);
        await database.SaveChangesAsync(cancellationToken);

        return mod;
    }

    public async Task<bool> ModNameExistsAsync(string name, CancellationToken cancellationToken = default)
    {
        await using ModCatalogDbContext database = await GetDatabaseAsync(cancellationToken);

        return await database.Mods.AnyAsync(mod => mod.Name == name, cancellationToken);
    }

    /// <summary>
    /// Add a mod. Its files and install state get the mod's <see cref="Mod.Id"/>, and a mod without an install
    /// state starts as "not installed, not wanted".
    /// </summary>
    public async Task AddModAsync(Mod mod, CancellationToken cancellationToken = default)
    {
        await using ModCatalogDbContext database = await GetDatabaseAsync(cancellationToken);

        AddMod(database, mod);
        await database.SaveChangesAsync(cancellationToken);
    }

    /// <summary>
    /// Bring a mod in line with a copy from the Api: add it when it is new, otherwise update its metadata and files and
    /// leave this device's own install state alone.
    /// </summary>
    public async Task UpsertModAsync(Mod mod, CancellationToken cancellationToken = default)
    {
        await using ModCatalogDbContext database = await GetDatabaseAsync(cancellationToken);

        Mod? existing = await database.Mods
            .Include(entity => entity.Files)
            .FirstOrDefaultAsync(entity => entity.Id == mod.Id, cancellationToken);

        if (existing is null)
            AddMod(database, mod);
        else
            UpdateMod(database, existing, mod);

        await database.SaveChangesAsync(cancellationToken);
    }

    // Its files and install state get the mod's id, and a mod without an install state starts as "not installed, not wanted".
    private static void AddMod(ModCatalogDbContext database, Mod mod)
    {
        foreach (ModFile file in mod.Files)
            file.ModId = mod.Id;

        mod.InstallState ??= new ModInstallState();
        mod.InstallState.ModId = mod.Id;

        database.Mods.Add(mod);
    }

    // Copies the metadata and the files of the new version onto the stored mod; its install state is not touched.
    private static void UpdateMod(ModCatalogDbContext database, Mod existing, Mod updated)
    {
        database.Entry(existing).CurrentValues.SetValues(updated);

        foreach (ModFile removedFile in existing.Files.Where(file => updated.Files.All(updatedFile => updatedFile.Id != file.Id)).ToList())
            existing.Files.Remove(removedFile);

        foreach (ModFile updatedFile in updated.Files)
        {
            updatedFile.ModId = updated.Id;

            ModFile? existingFile = existing.Files.FirstOrDefault(file => file.Id == updatedFile.Id);
            if (existingFile is null)
                existing.Files.Add(updatedFile);
            else
                database.Entry(existingFile).CurrentValues.SetValues(updatedFile);
        }
    }

    /// <summary>
    /// Remove the mod with this id, with its files and install state. Does nothing when there is no such mod.
    /// </summary>
    public async Task RemoveModAsync(Guid modId, CancellationToken cancellationToken = default)
    {
        await using ModCatalogDbContext database = await GetDatabaseAsync(cancellationToken);

        Mod? mod = await database.Mods.FirstOrDefaultAsync(entity => entity.Id == modId, cancellationToken);
        if (mod is null)
            return;

        database.Mods.Remove(mod);
        await database.SaveChangesAsync(cancellationToken);
    }

    private async Task<ModCatalogDbContext> GetDatabaseAsync(CancellationToken cancellationToken)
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
            return;

        if (hasTables)
        {
            if (!_options.RecreateWhenSchemaChanges)
                throw new InvalidOperationException($"The catalog database has schema version {version}, but this build needs version {SchemaVersion}. There are no migrations yet, so the database has to be recreated: delete it and import again.");

            await database.Database.EnsureDeletedAsync(cancellationToken);
        }

        await database.Database.EnsureCreatedAsync(cancellationToken);
        await database.Database.ExecuteSqlRawAsync($"PRAGMA user_version = {SchemaVersion}", cancellationToken);
    }

    private static async Task<(bool HasTables, long Version)> ReadSchemaStateAsync(ModCatalogDbContext database, CancellationToken cancellationToken)
    {
        System.Data.Common.DbConnection connection = database.Database.GetDbConnection();
        await connection.OpenAsync(cancellationToken);

        try
        {
            long tableCount = await ReadNumberAsync(connection, "SELECT COUNT(*) FROM sqlite_master WHERE type = 'table' AND name = 'Mods'", cancellationToken);
            long version = await ReadNumberAsync(connection, "PRAGMA user_version", cancellationToken);

            return (tableCount > 0, version);
        }
        finally
        {
            await connection.CloseAsync();
        }
    }

    private static async Task<long> ReadNumberAsync(System.Data.Common.DbConnection connection, string sql, CancellationToken cancellationToken)
    {
        await using System.Data.Common.DbCommand command = connection.CreateCommand();
        command.CommandText = sql;

        return Convert.ToInt64(await command.ExecuteScalarAsync(cancellationToken));
    }
}
