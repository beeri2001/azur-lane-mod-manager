using AzurLaneModManager.Mods;
using Microsoft.EntityFrameworkCore;

namespace AzurLaneModManager.Mods.Data;

/// <summary>
/// Reads and writes the drafts: mods that are still being uploaded. They are in their own tables, so no query for mods can
/// return one; the only place where mods and drafts meet is <see cref="CommitDraftAsync"/>.
/// </summary>
public sealed class ModDraftStore
{
    private readonly ModCatalogDatabase _database;

    public ModDraftStore(ModCatalogDatabase database)
    {
        _database = database;
    }

    /// <summary>
    /// All drafts with their files, the one that received something last first.
    /// </summary>
    public async Task<IReadOnlyList<ModDraft>> GetDraftsAsync(CancellationToken cancellationToken = default)
    {
        await using ModCatalogDbContext database = await _database.OpenAsync(cancellationToken);

        IQueryable<ModDraft> query =
            from draft in database.ModDrafts
                .Include(entity => entity.Files)
                .AsNoTracking()
            orderby draft.LastActivityUtc descending
            select draft;

        return await query.ToListAsync(cancellationToken);
    }

    /// <summary>
    /// One draft with its files, or null when there is no draft with that id.
    /// </summary>
    public async Task<ModDraft?> GetDraftAsync(Guid modId, CancellationToken cancellationToken = default)
    {
        await using ModCatalogDbContext database = await _database.OpenAsync(cancellationToken);

        IQueryable<ModDraft> query =
            from draft in database.ModDrafts
                .Include(entity => entity.Files)
                .AsNoTracking()
            where draft.Id == modId
            select draft;

        return await query.FirstOrDefaultAsync(cancellationToken);
    }

    public async Task<bool> DraftNameExistsAsync(string name, CancellationToken cancellationToken = default)
    {
        await using ModCatalogDbContext database = await _database.OpenAsync(cancellationToken);

        IQueryable<ModDraft> query =
            from draft in database.ModDrafts
            where draft.Name == name
            select draft;

        return await query.AnyAsync(cancellationToken);
    }

    /// <summary>
    /// Add a draft. Its files get the draft's <see cref="ModMetadata.Id"/>.
    /// </summary>
    public async Task AddDraftAsync(ModDraft newDraft, CancellationToken cancellationToken = default)
    {
        await using ModCatalogDbContext database = await _database.OpenAsync(cancellationToken);

        foreach (ModDraftFile file in newDraft.Files)
            file.ModId = newDraft.Id;

        database.ModDrafts.Add(newDraft);
        await database.SaveChangesAsync(cancellationToken);
    }

    /// <summary>
    /// Store what the Api received of one announced file (a file that was already there is replaced) and note the activity.
    /// Returns the stored file, or null when the draft has no file with that path.
    /// </summary>
    public async Task<ModDraftFile?> SaveDraftFileAsync(Guid modId, string targetPath, string contentHash, long contentLength, CancellationToken cancellationToken = default)
    {
        await using ModCatalogDbContext database = await _database.OpenAsync(cancellationToken);

        IQueryable<ModDraftFile> fileQuery =
            from file in database.ModDraftFiles
            where file.ModId == modId
            where file.TargetPath == targetPath
            select file;

        ModDraftFile? draftFile = await fileQuery.FirstOrDefaultAsync(cancellationToken);
        if (draftFile is null)
            return null;

        draftFile.ContentHash = contentHash;
        draftFile.ContentLength = contentLength;

        await NoteDraftActivityAsync(database, modId, null, cancellationToken);
        await database.SaveChangesAsync(cancellationToken);

        return draftFile;
    }

    public async Task MarkDraftPreviewReceivedAsync(Guid modId, CancellationToken cancellationToken = default)
    {
        await using ModCatalogDbContext database = await _database.OpenAsync(cancellationToken);

        await NoteDraftActivityAsync(database, modId, draft => draft.PreviewReceived = true, cancellationToken);
        await database.SaveChangesAsync(cancellationToken);
    }

    public async Task MarkDraftCardImageReceivedAsync(Guid modId, CancellationToken cancellationToken = default)
    {
        await using ModCatalogDbContext database = await _database.OpenAsync(cancellationToken);

        await NoteDraftActivityAsync(database, modId, draft => draft.CardImageReceived = true, cancellationToken);
        await database.SaveChangesAsync(cancellationToken);
    }

    /// <summary>
    /// Remove the draft with this id, with its files. Does nothing when there is no such draft.
    /// </summary>
    public async Task RemoveDraftAsync(Guid modId, CancellationToken cancellationToken = default)
    {
        await using ModCatalogDbContext database = await _database.OpenAsync(cancellationToken);

        IQueryable<ModDraft> query =
            from draft in database.ModDrafts
            where draft.Id == modId
            select draft;

        ModDraft? removedDraft = await query.FirstOrDefaultAsync(cancellationToken);
        if (removedDraft is null)
            return;

        database.ModDrafts.Remove(removedDraft);
        await database.SaveChangesAsync(cancellationToken);
    }

    /// <summary>
    /// Turn a draft into a mod: the mod is added and the draft with the same id is removed, in one step, so the mod is never
    /// in both places and never in neither.
    /// </summary>
    public async Task CommitDraftAsync(Mod newMod, CancellationToken cancellationToken = default)
    {
        await using ModCatalogDbContext database = await _database.OpenAsync(cancellationToken);

        IQueryable<ModDraft> query =
            from draft in database.ModDrafts
            where draft.Id == newMod.Id
            select draft;

        ModDraft? committedDraft = await query.FirstOrDefaultAsync(cancellationToken);
        if (committedDraft is not null)
            database.ModDrafts.Remove(committedDraft);

        ModCatalogStore.AddMod(database, newMod);
        await database.SaveChangesAsync(cancellationToken);
    }

    private static async Task NoteDraftActivityAsync(ModCatalogDbContext database, Guid modId, Action<ModDraft>? change, CancellationToken cancellationToken)
    {
        IQueryable<ModDraft> query =
            from draft in database.ModDrafts
            where draft.Id == modId
            select draft;

        ModDraft? changedDraft = await query.FirstOrDefaultAsync(cancellationToken);
        if (changedDraft is null)
            return;

        change?.Invoke(changedDraft);
        changedDraft.LastActivityUtc = DateTime.UtcNow;
    }
}
