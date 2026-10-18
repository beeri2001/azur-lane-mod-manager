using AzurLaneModManager.ApiContract.Discovery;
using AzurLaneModManager.DesktopApp.Uploads;
using AzurLaneModManager.DesktopApp.Uploads.Data;
using AzurLaneModManager.Events;
using AzurLaneModManager.Importing.Models.Reviewing;

namespace AzurLaneModManager.DesktopApp.ModUpload;

/// <summary>
/// The mods whose upload failed, kept on this PC (<see cref="FailedUploadStore"/>) until they are uploaded or forgotten,
/// each by its proposal. When an upload ends its failed mods are kept (<see cref="KeepAsync"/>); a mod reviewed again
/// (<see cref="CheckAgainAsync"/>) keeps its proposal, so once it is uploaded its failed upload goes, and when it fails
/// again its failed upload is updated with the new reason. Publishes <see cref="FailedUploadsChanged"/>.
/// </summary>
public sealed class FailedUploadService
{
    private readonly FailedUploadStore _store;
    private readonly UnfinishedUploadService _unfinishedUploadService;
    private readonly IEventBus _eventBus;
    private readonly Lock _lock = new Lock();
    // The proposals of the mods being uploaded right now: their failed uploads are not listed, and not checked again
    // meanwhile. An upload marks its mods before it starts and unmarks them only once their failures are kept.
    private readonly HashSet<Guid> _proposedModIdsBeingUploaded = [];

    public FailedUploadService(FailedUploadStore store, UnfinishedUploadService unfinishedUploadService, IEventBus eventBus)
    {
        _store = store;
        _unfinishedUploadService = unfinishedUploadService;
        _eventBus = eventBus;
    }

    /// <summary>
    /// The failed uploads kept, oldest first, but for those whose mods are being uploaded again right now.
    /// </summary>
    public async Task<IReadOnlyList<FailedUpload>> GetFailedUploadsAsync()
    {
        // An upload that ends while the store is read removes its mods' failed uploads and only then unmarks them, so a
        // mod marked when the read started stays out too: what was read may still hold its failed upload.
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
    /// The failed uploads to review and upload again (each one's <see cref="FailedUpload.Restore"/> gives the mod with the
    /// user's edits, and its <see cref="FailedUpload.Outcome"/> why it failed). First the drafts they left on
    /// <paramref name="api"/> are dropped, as those hold the mods' names there; without a mod server (null) they stay, and
    /// are dropped when the mods' upload starts.
    /// </summary>
    public async Task<IReadOnlyList<FailedUpload>> CheckAgainAsync(DiscoveredApi? api)
    {
        if (api is not null)
            await DropLeftDraftsAsync(api, await GetFailedUploadsAsync());

        return await GetFailedUploadsAsync();
    }

    /// <summary>
    /// Stop keeping the failed upload of the proposal with this id. A draft it left on the mod server stays there, among
    /// the unfinished uploads.
    /// </summary>
    public async Task ForgetAsync(Guid proposedModId)
    {
        await _store.RemoveAsync(proposedModId);

        _eventBus.Publish(new FailedUploadsChanged());
    }

    /// <summary>
    /// An upload of <paramref name="mods"/> to <paramref name="api"/> starts: the failed uploads of mods reviewed again
    /// are not listed or checked again until it ends (<see cref="KeepAsync"/>), and the drafts they left there that are
    /// still there (the mod server could not be reached when they were checked again) are dropped, as those hold the
    /// mods' names.
    /// </summary>
    public async Task UploadingAsync(DiscoveredApi api, IReadOnlyList<ReviewedMod> mods)
    {
        HashSet<Guid> proposedModIds = ProposedModIdsOf(mods);
        lock (_lock)
            _proposedModIdsBeingUploaded.UnionWith(proposedModIds);

        IReadOnlyList<FailedUpload> failedUploads = await _store.GetFailedUploadsAsync();

        IEnumerable<FailedUpload> checkedAgainQuery =
            from failedUpload in failedUploads
            where proposedModIds.Contains(failedUpload.ProposedMod.Id)
            select failedUpload;

        List<FailedUpload> checkedAgain = checkedAgainQuery.ToList();

        if (checkedAgain.Count == 0)
            return;

        _eventBus.Publish(new FailedUploadsChanged());
        await DropLeftDraftsAsync(api, checkedAgain);
    }

    /// <summary>
    /// Keep the mods of an upload to <paramref name="api"/> that ended whose upload failed, and stop keeping the failed
    /// uploads of mods reviewed again that were uploaded now. A mod that fails once more keeps the draft its earlier
    /// failure left, when that was not dropped. A mod of <paramref name="mods"/> without a result (the upload stopped
    /// before it) keeps its failed upload, which is listed again.
    /// </summary>
    public async Task KeepAsync(DiscoveredApi api, IReadOnlyList<ReviewedMod> mods, IReadOnlyList<ModUploadResult> results)
    {
        try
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
        finally
        {
            HashSet<Guid> proposedModIds = ProposedModIdsOf(mods);
            lock (_lock)
                _proposedModIdsBeingUploaded.ExceptWith(proposedModIds);
        }

        _eventBus.Publish(new FailedUploadsChanged());
    }

    private static HashSet<Guid> ProposedModIdsOf(IReadOnlyList<ReviewedMod> mods)
    {
        IEnumerable<Guid> query =
            from mod in mods
            select mod.ProposedMod.Id;

        return query.ToHashSet();
    }

    // Only a draft on this mod server can be dropped here; one on another stays until that one is found again.
    private async Task DropLeftDraftsAsync(DiscoveredApi api, IReadOnlyList<FailedUpload> failedUploads)
    {
        foreach (FailedUpload failedUpload in failedUploads)
        {
            if (failedUpload.LeftDraftId is not Guid leftDraftId || failedUpload.LeftDraftServer != api.BaseUri)
                continue;

            if (await _unfinishedUploadService.TryDropAsync(api, leftDraftId))
                await _store.ClearLeftDraftAsync(failedUpload.ProposedMod.Id);
        }
    }
}
