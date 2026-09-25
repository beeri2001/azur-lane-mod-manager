using AzurLaneModManager.Core.Mods;
using Microsoft.EntityFrameworkCore;

namespace AzurLaneModManager.MobileApp.Data;

/// <summary>
/// Reads and writes the phone's local mod catalog. Creates the database on first use.
/// </summary>
public sealed class ModCatalogStore
{
    private readonly IDbContextFactory<ModCatalogDbContext> _dbContextFactory;
    private readonly SemaphoreSlim _initializeLock = new(1, 1);
    private bool _isInitialized;

    public ModCatalogStore(IDbContextFactory<ModCatalogDbContext> dbContextFactory)
    {
        _dbContextFactory = dbContextFactory;
    }

    /// <summary>
    /// All mods with their files and install state, ordered by name.
    /// </summary>
    public async Task<IReadOnlyList<Mod>> GetModsAsync(CancellationToken cancellationToken = default)
    {
        await using ModCatalogDbContext database = await CreateDatabaseAsync(cancellationToken);

        return await database.Mods
            .Include(mod => mod.Files)
            .Include(mod => mod.InstallState)
            .AsNoTracking()
            .OrderBy(mod => mod.Name)
            .ToListAsync(cancellationToken);
    }

    public async Task<int> CountModsAsync(CancellationToken cancellationToken = default)
    {
        await using ModCatalogDbContext database = await CreateDatabaseAsync(cancellationToken);

        return await database.Mods.CountAsync(cancellationToken);
    }

    /// <summary>
    /// Add a mod. Its files and install state get the mod's <see cref="Mod.Id"/>, and a mod without an install
    /// state starts as "not installed, not wanted".
    /// </summary>
    public async Task AddModAsync(Mod mod, CancellationToken cancellationToken = default)
    {
        foreach (ModFile file in mod.Files)
            file.ModId = mod.Id;

        mod.InstallState ??= new ModInstallState();
        mod.InstallState.ModId = mod.Id;

        await using ModCatalogDbContext database = await CreateDatabaseAsync(cancellationToken);

        database.Mods.Add(mod);
        await database.SaveChangesAsync(cancellationToken);
    }

    private async Task<ModCatalogDbContext> CreateDatabaseAsync(CancellationToken cancellationToken)
    {
        ModCatalogDbContext database = await _dbContextFactory.CreateDbContextAsync(cancellationToken);

        if (_isInitialized)
            return database;

        await _initializeLock.WaitAsync(cancellationToken);
        try
        {
            if (!_isInitialized)
            {
                await database.Database.EnsureCreatedAsync(cancellationToken);
                _isInitialized = true;
            }
        }
        finally
        {
            _initializeLock.Release();
        }

        return database;
    }
}
