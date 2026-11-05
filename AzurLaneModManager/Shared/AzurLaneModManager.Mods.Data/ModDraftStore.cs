using AzurLaneModManager.Mods;
using AzurLaneModManager.Mods.Drafts;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;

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
    /// All drafts with their files and unused files, the one that received something last first.
    /// </summary>
    public async Task<IReadOnlyList<ModDraft>> GetDraftsAsync(CancellationToken cancellationToken = default)
    {
        await using ModCatalogDbContext database = await _database.OpenForReadingAsync(cancellationToken);

        IQueryable<ModDraft> query =
            from draft in database.ModDrafts
                .Include(entity => entity.Files)
                .Include(entity => entity.UnusedFiles)
                .AsNoTracking()
            orderby draft.LastActivityUtc descending
            select draft;

        return await query.ToListAsync(cancellationToken);
    }

    /// <summary>
    /// One draft with its files and unused files, or null when there is no draft with that id.
    /// </summary>
    public async Task<ModDraft?> GetDraftAsync(Guid modId, CancellationToken cancellationToken = default)
    {
        await using ModCatalogDbContext database = await _database.OpenForReadingAsync(cancellationToken);

        IQueryable<ModDraft> query =
            from draft in database.ModDrafts
                .Include(entity => entity.Files)
                .Include(entity => entity.UnusedFiles)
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
    /// Whether a draft other than the one with <paramref name="modId"/> has this name.
    /// </summary>
    public async Task<bool> OtherDraftNameExistsAsync(Guid modId, string name, CancellationToken cancellationToken = default)
    {
        await using ModCatalogDbContext database = await _database.OpenAsync(cancellationToken);

        IQueryable<ModDraft> query =
            from draft in database.ModDrafts
            where draft.Name == name
            where draft.Id != modId
            select draft;

        return await query.AnyAsync(cancellationToken);
    }

    /// <summary>
    /// Give the draft with <paramref name="changedDraft"/>'s id the details of <paramref name="changedDraft"/>, and note
    /// the activity. A file or unused file it still announces (its path, in any letter case) keeps what arrived for it
    /// and its stored path; one it no longer announces goes, and a new one is announced as not arrived. A preview or card
    /// image it no longer announces counts as not received. Returns whether there was such a draft.
    /// </summary>
    public async Task<bool> ChangeDraftAsync(ModDraft changedDraft, CancellationToken cancellationToken = default)
    {
        await using ModCatalogDbContext database = await _database.OpenAsync(cancellationToken);
        // From the read on: the draft and its lists are read by separate queries, and no other write may come between
        // them or between the read and this one.
        await using IDbContextTransaction transaction = await database.Database.BeginTransactionAsync(cancellationToken);

        IQueryable<ModDraft> query =
            from draft in database.ModDrafts
                .Include(entity => entity.Files)
                .Include(entity => entity.UnusedFiles)
            where draft.Id == changedDraft.Id
            select draft;

        ModDraft? storedDraft = await query.FirstOrDefaultAsync(cancellationToken);
        if (storedDraft is null)
            return false;

        storedDraft.Name = changedDraft.Name;
        storedDraft.Description = changedDraft.Description;
        storedDraft.Authors = changedDraft.Authors.ToList();
        storedDraft.Source = changedDraft.Source;
        storedDraft.Category = changedDraft.Category;
        storedDraft.SubCategory = changedDraft.SubCategory;
        storedDraft.ShipIds = changedDraft.ShipIds.ToList();
        storedDraft.Tags = changedDraft.Tags.ToList();
        storedDraft.PreviewPlacement = changedDraft.PreviewPlacement.Copy();
        storedDraft.ExpectsPreview = changedDraft.ExpectsPreview;
        storedDraft.ExpectsCardImage = changedDraft.ExpectsCardImage;
        storedDraft.PreviewReceived = storedDraft.PreviewReceived && changedDraft.ExpectsPreview;
        storedDraft.CardImageReceived = storedDraft.CardImageReceived && changedDraft.ExpectsCardImage;
        storedDraft.LastActivityUtc = DateTime.UtcNow;

        HashSet<string> announcedPaths = new HashSet<string>(changedDraft.Files.Select(file => file.TargetPath), StringComparer.OrdinalIgnoreCase);
        HashSet<string> storedPaths = new HashSet<string>(storedDraft.Files.Select(file => file.TargetPath), StringComparer.OrdinalIgnoreCase);

        IEnumerable<ModDraftFile> droppedFileQuery =
            from file in storedDraft.Files
            where !announcedPaths.Contains(file.TargetPath)
            select file;

        IEnumerable<ModDraftFile> newFileQuery =
            from file in changedDraft.Files
            where !storedPaths.Contains(file.TargetPath)
            select new ModDraftFile { Id = Guid.NewGuid(), ModId = storedDraft.Id, TargetPath = file.TargetPath };

        List<ModDraftFile> droppedFiles = droppedFileQuery.ToList();
        List<ModDraftFile> newFiles = newFileQuery.ToList();

        foreach (ModDraftFile droppedFile in droppedFiles)
            storedDraft.Files.Remove(droppedFile);

        // Through the set: a file with its id set, found in the draft's collection, would be taken for one stored already.
        foreach (ModDraftFile newFile in newFiles)
            database.ModDraftFiles.Add(newFile);

        ChangeUnusedFiles(database, storedDraft, changedDraft);
        await database.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);

        return true;
    }

    /// <summary>
    /// Add a draft. Its files and unused files get the draft's <see cref="ModMetadata.Id"/>.
    /// </summary>
    public async Task AddDraftAsync(ModDraft newDraft, CancellationToken cancellationToken = default)
    {
        await using ModCatalogDbContext database = await _database.OpenAsync(cancellationToken);

        foreach (ModDraftFile file in newDraft.Files)
            file.ModId = newDraft.Id;

        foreach (ModDraftUnusedFile unusedFile in newDraft.UnusedFiles)
            unusedFile.ModId = newDraft.Id;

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

    /// <summary>
    /// Store what the Api received of one announced unused file (a file that was already there is replaced) and note the
    /// activity. Returns the stored file, or null when the draft has no unused file with that path.
    /// </summary>
    public async Task<ModDraftUnusedFile?> SaveDraftUnusedFileAsync(Guid modId, string path, string contentHash, long contentLength, CancellationToken cancellationToken = default)
    {
        await using ModCatalogDbContext database = await _database.OpenAsync(cancellationToken);

        IQueryable<ModDraftUnusedFile> fileQuery =
            from file in database.ModDraftUnusedFiles
            where file.ModId == modId
            where file.Path == path
            select file;

        ModDraftUnusedFile? draftFile = await fileQuery.FirstOrDefaultAsync(cancellationToken);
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

    // As the files: one still announced keeps what arrived for it, one no longer announced goes, and a new one is
    // announced as not arrived.
    private static void ChangeUnusedFiles(ModCatalogDbContext database, ModDraft storedDraft, ModDraft changedDraft)
    {
        HashSet<string> announcedPaths = new HashSet<string>(changedDraft.UnusedFiles.Select(file => file.Path), StringComparer.OrdinalIgnoreCase);
        HashSet<string> storedPaths = new HashSet<string>(storedDraft.UnusedFiles.Select(file => file.Path), StringComparer.OrdinalIgnoreCase);

        IEnumerable<ModDraftUnusedFile> newFileQuery =
            from file in changedDraft.UnusedFiles
            where !storedPaths.Contains(file.Path)
            select new ModDraftUnusedFile { Id = Guid.NewGuid(), ModId = storedDraft.Id, Path = file.Path };

        List<ModDraftUnusedFile> newFiles = newFileQuery.ToList();

        storedDraft.UnusedFiles.RemoveAll(file => !announcedPaths.Contains(file.Path));

        // Through the set, as the files are.
        foreach (ModDraftUnusedFile newFile in newFiles)
            database.ModDraftUnusedFiles.Add(newFile);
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
