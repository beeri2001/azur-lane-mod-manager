using AzurLaneModManager.DesktopApp.Uploads.Data.Configurations;
using AzurLaneModManager.DesktopApp.Uploads;
using AzurLaneModManager.Importing.Models.Planning;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.ChangeTracking;

namespace AzurLaneModManager.DesktopApp.Uploads.Data;

/// <summary>
/// Reads and writes the failed uploads kept on this PC, each with its proposal and the proposal's files, so they are still
/// there after the app restarts. A failed upload goes by its proposal's id. The database is created on first use (see
/// <see cref="FailedUploadDatabase"/>).
/// </summary>
public sealed class FailedUploadStore
{
    private readonly FailedUploadDatabase _database;

    public FailedUploadStore(FailedUploadDatabase database)
    {
        _database = database;
    }

    /// <summary>
    /// Get the database ready before a page needs it: create or check it, and read it once, so EF Core has built its
    /// model and compiled the read by then. The first read of a run took about 0.3 s, most of it before its first await.
    /// </summary>
    /// <exception cref="InvalidOperationException">
    /// The file is another kind of database (see <see cref="FailedUploadDatabase"/>).
    /// </exception>
    public Task PrepareAsync(CancellationToken cancellationToken = default) =>
        GetFailedUploadsAsync(cancellationToken);

    /// <summary>
    /// All failed uploads kept, with their proposals and the proposals' files (in the planner's order), oldest first.
    /// </summary>
    public async Task<IReadOnlyList<FailedUpload>> GetFailedUploadsAsync(CancellationToken cancellationToken = default)
    {
        await using FailedUploadDbContext database = await _database.OpenAsync(cancellationToken);

        IQueryable<FailedUpload> query =
            from failedUpload in database.FailedUploads
                .Include(entity => entity.ProposedMod)
                .ThenInclude(mod => mod.Files.OrderBy(file => EF.Property<int>(file, ProposedFileConfiguration.PositionProperty)))
                .AsNoTracking()
            orderby failedUpload.FailedAtUtc
            select failedUpload;

        return await query.ToListAsync(cancellationToken);
    }

    /// <summary>
    /// Keep <paramref name="failedUploads"/>, and stop keeping those of the proposals with
    /// <paramref name="removedProposedModIds"/>, all at once. A failed upload of a proposal that has none yet is added with
    /// the proposal and its files; one that has one is updated in its place: the review, why it failed, the draft it
    /// left, and the proposal's draft, which holds the user's edits. A removed one goes with its proposal and files; a
    /// proposal without a failed upload is passed over.
    /// </summary>
    public async Task SaveAsync(IReadOnlyList<FailedUpload> failedUploads, IReadOnlyCollection<Guid> removedProposedModIds, CancellationToken cancellationToken = default)
    {
        await using FailedUploadDbContext database = await _database.OpenAsync(cancellationToken);

        IEnumerable<Guid> keptIdQuery =
            from failedUpload in failedUploads
            select failedUpload.ProposedMod.Id;

        List<Guid> touchedIds = keptIdQuery.Concat(removedProposedModIds).ToList();

        IQueryable<FailedUpload> storedQuery =
            from failedUpload in database.FailedUploads.Include(entity => entity.ProposedMod)
            where touchedIds.Contains(EF.Property<Guid>(failedUpload, FailedUploadConfiguration.ProposedModIdProperty))
            select failedUpload;

        List<FailedUpload> storedFailedUploads = await storedQuery.ToListAsync(cancellationToken);
        Dictionary<Guid, FailedUpload> storedById = storedFailedUploads.ToDictionary(failedUpload => failedUpload.ProposedMod.Id);

        foreach (Guid removedId in removedProposedModIds)
        {
            if (storedById.TryGetValue(removedId, out FailedUpload? stored))
                Remove(database, stored);
        }

        foreach (FailedUpload failedUpload in failedUploads)
        {
            if (storedById.TryGetValue(failedUpload.ProposedMod.Id, out FailedUpload? stored))
                Update(database, stored, failedUpload);
            else
                Add(database, failedUpload);
        }

        await database.SaveChangesAsync(cancellationToken);
    }

    /// <summary>
    /// Stop keeping the failed upload of the proposal with this id, with the proposal and its files. Does nothing when it
    /// has none.
    /// </summary>
    public Task RemoveAsync(Guid proposedModId, CancellationToken cancellationToken = default) =>
        SaveAsync([], [proposedModId], cancellationToken);

    /// <summary>
    /// Forget the draft the failed upload of the proposal with this id left on a mod server, once it was dropped there.
    /// Does nothing when the proposal has no failed upload.
    /// </summary>
    public async Task ClearLeftDraftAsync(Guid proposedModId, CancellationToken cancellationToken = default)
    {
        await using FailedUploadDbContext database = await _database.OpenAsync(cancellationToken);

        IQueryable<FailedUpload> query =
            from failedUpload in database.FailedUploads
            where EF.Property<Guid>(failedUpload, FailedUploadConfiguration.ProposedModIdProperty) == proposedModId
            select failedUpload;

        FailedUpload? stored = await query.FirstOrDefaultAsync(cancellationToken);
        if (stored is null)
            return;

        EntityEntry<FailedUpload> entry = database.Entry(stored);
        entry.Property(entity => entity.LeftDraftId).CurrentValue = null;
        entry.Property(entity => entity.LeftDraftServer).CurrentValue = null;
        await database.SaveChangesAsync(cancellationToken);
    }

    // The proposal and its files come along, each file with its place among them.
    private static void Add(FailedUploadDbContext database, FailedUpload failedUpload)
    {
        database.FailedUploads.Add(failedUpload);

        IReadOnlyList<ProposedFile> files = failedUpload.ProposedMod.Files;
        for (int position = 0; position < files.Count; position++)
            database.Entry(files[position]).Property(ProposedFileConfiguration.PositionProperty).CurrentValue = position;
    }

    // The proposal's files never change once it is planned, so only its own row is updated with the failed upload's.
    private static void Update(FailedUploadDbContext database, FailedUpload stored, FailedUpload failedUpload)
    {
        database.Entry(stored).CurrentValues.SetValues(failedUpload);

        EntityEntry<ProposedMod> proposal = database.Entry(stored.ProposedMod);
        proposal.CurrentValues.SetValues(failedUpload.ProposedMod);
        proposal.Reference(mod => mod.ModDraft).TargetEntry!.CurrentValues.SetValues(failedUpload.ProposedMod.ModDraft);
    }

    // The proposal's files go with the proposal.
    private static void Remove(FailedUploadDbContext database, FailedUpload stored)
    {
        database.FailedUploads.Remove(stored);
        database.ProposedMods.Remove(stored.ProposedMod);
    }
}
