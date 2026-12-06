using AzurLaneModManager.ApiSearch.Discovery;
using AzurLaneModManager.DesktopApp.Uploads;
using AzurLaneModManager.DesktopApp.Uploads.Data;
using AzurLaneModManager.Events;
using AzurLaneModManager.Importing.Models.Reviewing;

namespace AzurLaneModManager.DesktopApp.ModUpload;

/// <summary>
/// The mods whose upload failed, kept on this PC (<see cref="FailedUploadStore"/>) until they are uploaded or forgotten, each by its proposal, with the draft the
///  upload left on the mod server: the next upload of the mod goes on with it (<see cref="GetLeftDraftsAsync"/>).
/// A failed mod is kept as soon as its upload fails (<see cref="KeepResultAsync"/>), so it stays kept when the app ends before the whole upload does.
/// A mod reviewed again (<see cref="CheckAgainAsync"/>) keeps its proposal, so once it is uploaded its failed upload goes, and when it fails again its failed upload is updated with the new reason.
/// Publishes <see cref="FailedUploadsChanged"/>.
/// </summary>
public sealed class FailedUploadService
{
    private readonly FailedUploadStore _store;
    private readonly IEventBus _eventBus;
    private readonly Lock _lock = new Lock();
    // The proposals of the mods being uploaded right now: their failed uploads are not listed, and not checked again meanwhile.
    // An upload marks its mods before it starts and unmarks them only once their failures are kept.
    private readonly HashSet<Guid> _proposedModIdsBeingUploaded = [];

    public FailedUploadService(FailedUploadStore store, IEventBus eventBus)
    {
        _store = store;
        _eventBus = eventBus;
    }

    /// <summary>
    /// The failed uploads kept, oldest first, but for those whose mods are being uploaded again right now.
    /// </summary>
    public async Task<IReadOnlyList<FailedUpload>> GetFailedUploadsAsync()
    {
        // An upload that ends while the store is read removes its mods' failed uploads and only then unmarks them, so a mod marked when the read started stays out too:
        //  what was read may still hold its failed upload.
        HashSet<Guid> markedBeforeReading;
        lock (_lock)
            markedBeforeReading = new HashSet<Guid>(_proposedModIdsBeingUploaded);

        IReadOnlyList<FailedUpload> failedUploads = await _store.GetFailedUploadsAsync();

        lock (_lock)
        {
            IEnumerable<FailedUpload> query =
                from failedUpload in failedUploads
                where !markedBeforeReading.Contains(failedUpload.ProposedMod.Id)
                where !_proposedModIdsBeingUploaded.Contains(failedUpload.ProposedMod.Id)
                select failedUpload;

            return query.ToList();
        }
    }

    /// <summary>
    /// The failed uploads to review and upload again (each one's <see cref="FailedUpload.Restore"/> gives the mod with the user's edits, and its
    ///  <see cref="FailedUpload.Outcome"/> why it failed).
    /// The drafts they left stay: their uploads go on with them.
    /// </summary>
    public Task<IReadOnlyList<FailedUpload>> CheckAgainAsync() =>
        GetFailedUploadsAsync();

    /// <summary>
    /// The drafts the kept failed uploads left on <paramref name="api"/>, by the id of their mods' proposals; also those of mods being uploaded again right now.
    /// A draft left on another mod server is not among them.
    /// </summary>
    public async Task<IReadOnlyDictionary<Guid, Guid>> GetLeftDraftsAsync(DiscoveredApi api)
    {
        IReadOnlyList<FailedUpload> failedUploads = await _store.GetFailedUploadsAsync();
        Dictionary<Guid, Guid> leftDraftIds = [];

        foreach (FailedUpload failedUpload in failedUploads)
        {
            if (failedUpload.LeftDraftId is Guid leftDraftId && failedUpload.LeftDraftServer == api.BaseUri)
                leftDraftIds[failedUpload.ProposedMod.Id] = leftDraftId;
        }

        return leftDraftIds;
    }

    /// <summary>
    /// Stop keeping the failed upload of the proposal with this id.
    /// A draft it left on the mod server stays there, among the unfinished uploads.
    /// </summary>
    public async Task ForgetAsync(Guid proposedModId)
    {
        await _store.RemoveAsync(proposedModId);

        _eventBus.Publish(new FailedUploadsChanged());
    }

    /// <summary>
    /// An upload of <paramref name="mods"/> starts: the failed uploads of mods reviewed again are not listed or checked again until it ends (<see cref="KeepAsync"/>).
    /// </summary>
    public async Task UploadingAsync(IReadOnlyList<ReviewedMod> mods)
    {
        HashSet<Guid> proposedModIds = ProposedModIdsOf(mods);
        lock (_lock)
            _proposedModIdsBeingUploaded.UnionWith(proposedModIds);

        IReadOnlyList<FailedUpload> failedUploads = await _store.GetFailedUploadsAsync();
        if (failedUploads.Any(failedUpload => proposedModIds.Contains(failedUpload.ProposedMod.Id)))
            _eventBus.Publish(new FailedUploadsChanged());
    }

    /// <summary>
    /// Keep the mod of <paramref name="result"/> when its upload to <paramref name="api"/> failed, or stop keeping its earlier failed upload when it was uploaded, while
    ///  the upload of the mods after it goes on.
    /// The mod is listed once the whole upload ends (<see cref="KeepAsync"/>).
    /// </summary>
    public Task KeepResultAsync(DiscoveredApi api, ModUploadResult result) =>
        SaveResultsAsync(api, [result]);

    /// <summary>
    /// Keep the mods of an upload to <paramref name="api"/> that ended whose upload failed, and stop keeping the failed uploads of mods reviewed again that were uploaded now.
    /// A mod that fails once more without leaving a draft keeps the draft its earlier failure left.
    /// A mod of <paramref name="mods"/> without a result (the upload stopped before it) keeps its failed upload, which is listed again.
    /// </summary>
    public async Task KeepAsync(DiscoveredApi api, IReadOnlyList<ReviewedMod> mods, IReadOnlyList<ModUploadResult> results)
    {
        try
        {
            await SaveResultsAsync(api, results);
        }
        finally
        {
            HashSet<Guid> proposedModIds = ProposedModIdsOf(mods);
            lock (_lock)
                _proposedModIdsBeingUploaded.ExceptWith(proposedModIds);
        }

        _eventBus.Publish(new FailedUploadsChanged());
    }

    private async Task SaveResultsAsync(DiscoveredApi api, IReadOnlyList<ModUploadResult> results)
    {
        IReadOnlyList<FailedUpload> keptFailedUploads = await _store.GetFailedUploadsAsync();
        Dictionary<Guid, FailedUpload> keptByProposedModId = keptFailedUploads.ToDictionary(failedUpload => failedUpload.ProposedMod.Id);

        List<FailedUpload> failedUploads = [];
        List<Guid> uploadedIds = [];
        foreach (ModUploadResult result in results)
        {
            Guid proposedModId = result.Mod.ProposedMod.Id;
            FailedUpload? earlierFailedUpload = keptByProposedModId.GetValueOrDefault(proposedModId);
            if (result.Outcome != ModUploadOutcome.Uploaded)
                failedUploads.Add(FailedUpload.Factory.Create(result, api.BaseUri, earlierFailedUpload));
            else if (earlierFailedUpload is not null)
                uploadedIds.Add(proposedModId);
        }

        await _store.SaveAsync(failedUploads, uploadedIds);
    }

    private static HashSet<Guid> ProposedModIdsOf(IReadOnlyList<ReviewedMod> mods)
    {
        IEnumerable<Guid> query =
            from mod in mods
            select mod.ProposedMod.Id;

        return query.ToHashSet();
    }
}
