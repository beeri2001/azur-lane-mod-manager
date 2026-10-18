using AzurLaneModManager.DesktopApp.Uploads.Data.Configurations;
using AzurLaneModManager.DesktopApp.Uploads;
using AzurLaneModManager.Importing.Models.Planning;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.ChangeTracking;

namespace AzurLaneModManager.DesktopApp.Uploads.Data;

/// <summary>
/// Reads and writes the failed uploads kept on this PC, each with its proposal and the proposal's files, so they are still
/// there after the app restarts. The database is created on first use (see <see cref="FailedUploadDatabase"/>).
/// </summary>
public sealed class FailedUploadStore
{
    private readonly FailedUploadDatabase _database;

    public FailedUploadStore(FailedUploadDatabase database)
    {
        _database = database;
    }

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
    /// Keep <paramref name="failedUploads"/> and stop keeping the failed uploads with <paramref name="removedIds"/>, all at
    /// once. A failed upload that is new is added with its proposal and files; one already kept (the same id) is updated:
    /// its review, why it failed, and its proposal's draft, which holds the user's edits. A removed one goes with its
    /// proposal and files; an id that is not kept is passed over.
    /// </summary>
    public async Task SaveAsync(IReadOnlyList<FailedUpload> failedUploads, IReadOnlyCollection<Guid> removedIds, CancellationToken cancellationToken = default)
    {
        await using FailedUploadDbContext database = await _database.OpenAsync(cancellationToken);

        IEnumerable<Guid> keptIdQuery =
            from failedUpload in failedUploads
            select failedUpload.Id;

        List<Guid> touchedIds = keptIdQuery.Concat(removedIds).ToList();

        IQueryable<FailedUpload> storedQuery =
            from failedUpload in database.FailedUploads.Include(entity => entity.ProposedMod)
            where touchedIds.Contains(failedUpload.Id)
            select failedUpload;

        List<FailedUpload> storedFailedUploads = await storedQuery.ToListAsync(cancellationToken);
        Dictionary<Guid, FailedUpload> storedById = storedFailedUploads.ToDictionary(failedUpload => failedUpload.Id);

        foreach (Guid removedId in removedIds)
        {
            if (storedById.TryGetValue(removedId, out FailedUpload? stored))
                Remove(database, stored);
        }

        foreach (FailedUpload failedUpload in failedUploads)
        {
            if (storedById.TryGetValue(failedUpload.Id, out FailedUpload? stored))
                Update(database, stored, failedUpload);
            else
                Add(database, failedUpload);
        }

        await database.SaveChangesAsync(cancellationToken);
    }

    /// <summary>
    /// Stop keeping the failed upload with this id, with its proposal and files. Does nothing when it is not kept.
    /// </summary>
    public Task RemoveAsync(Guid failedUploadId, CancellationToken cancellationToken = default) =>
        SaveAsync([], [failedUploadId], cancellationToken);

    /// <summary>
    /// Forget the draft the failed upload with this id left on the mod server, once it was dropped there. Does nothing
    /// when the failed upload is not kept.
    /// </summary>
    public async Task ClearLeftDraftAsync(Guid failedUploadId, CancellationToken cancellationToken = default)
    {
        await using FailedUploadDbContext database = await _database.OpenAsync(cancellationToken);

        IQueryable<FailedUpload> query =
            from failedUpload in database.FailedUploads
            where failedUpload.Id == failedUploadId
            select failedUpload;

        FailedUpload? stored = await query.FirstOrDefaultAsync(cancellationToken);
        if (stored is null)
            return;

        database.Entry(stored).Property(entity => entity.LeftDraftId).CurrentValue = null;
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
