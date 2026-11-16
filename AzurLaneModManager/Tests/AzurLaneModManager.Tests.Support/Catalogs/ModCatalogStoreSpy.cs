using AzurLaneModManager.Mods.Data;
using AzurLaneModManager.Mods.Files;
using Microsoft.EntityFrameworkCore;

namespace AzurLaneModManager.Tests.Support.Catalogs;

/// <summary>
/// The catalog store with the lookups only the tests need, so the store itself has none of them.
/// </summary>
public sealed class ModCatalogStoreSpy : ModCatalogStore
{
    private readonly ModCatalogDatabase _database;

    public ModCatalogStoreSpy(ModCatalogDatabase database)
        : base(database)
    {
        _database = database;
    }

    public async Task<int> CountModsAsync(CancellationToken cancellationToken = default)
    {
        await using ModCatalogDbContext database = await _database.OpenAsync(cancellationToken);

        return await database.Mods.CountAsync(cancellationToken);
    }

    /// <summary>
    /// One file of a mod, or null when the mod has no file with that id.
    /// </summary>
    public async Task<ModFile?> FindFileAsync(Guid modId, Guid fileId, CancellationToken cancellationToken = default)
    {
        await using ModCatalogDbContext database = await _database.OpenAsync(cancellationToken);

        IQueryable<ModFile> query =
            from file in database.ModFiles.AsNoTracking()
            where file.ModId == modId
            where file.Id == fileId
            select file;

        return await query.FirstOrDefaultAsync(cancellationToken);
    }

    /// <summary>
    /// One unused file of a mod, or null when the mod has no unused file with that id.
    /// </summary>
    public async Task<ModUnusedFile?> FindUnusedFileAsync(Guid modId, Guid fileId, CancellationToken cancellationToken = default)
    {
        await using ModCatalogDbContext database = await _database.OpenAsync(cancellationToken);

        IQueryable<ModUnusedFile> query =
            from file in database.ModUnusedFiles.AsNoTracking()
            where file.ModId == modId
            where file.Id == fileId
            select file;

        return await query.FirstOrDefaultAsync(cancellationToken);
    }
}
