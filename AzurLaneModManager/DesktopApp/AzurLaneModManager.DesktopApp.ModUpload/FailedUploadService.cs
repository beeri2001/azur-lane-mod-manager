using System.Text.Json;
using AzurLaneModManager.ApiContract.Discovery;
using AzurLaneModManager.DesktopApp.ApiIntegration;
using AzurLaneModManager.DesktopApp.Uploads;
using AzurLaneModManager.DesktopApp.Uploads.Data;
using AzurLaneModManager.Events;
using AzurLaneModManager.Importing.Models.Reviewing;

namespace AzurLaneModManager.DesktopApp.ModUpload;

/// <summary>
/// The mods whose upload failed, kept on this PC (<see cref="FailedUploadStore"/>) until they are uploaded or forgotten.
/// When an upload ends its failed mods are kept (<see cref="KeepAsync"/>); a mod checked again
/// (<see cref="CheckAgainAsync"/>) takes the place of the failed upload it came from, so once it is uploaded it is no
/// longer kept, and when it fails again it is kept with the new reason. Publishes <see cref="FailedUploadsChanged"/>.
/// </summary>
public sealed class FailedUploadService
{
    private readonly FailedUploadStore _store;
    private readonly ModDraftClient _modDraftClient;
    private readonly IEventBus _eventBus;
    // One check again or keep at a time, so a check never restores a failed upload that an ending upload replaces.
    private readonly SemaphoreSlim _gate = new SemaphoreSlim(1, 1);
    private readonly Lock _lock = new Lock();
    // The failed upload each mod checked again came from, so the mod's next upload replaces it.
    private readonly Dictionary<ReviewedMod, FailedUpload> _failedUploadsByMod = [];
    // The failed uploads whose mods are being uploaded again right now: not listed, and not checked again meanwhile.
    private readonly HashSet<Guid> _failedUploadIdsBeingUploaded = [];

    public FailedUploadService(FailedUploadStore store, ModDraftClient modDraftClient, IEventBus eventBus)
    {
        _store = store;
        _modDraftClient = modDraftClient;
        _eventBus = eventBus;
    }

    /// <summary>
    /// The failed uploads kept, oldest first, but for those whose mods are being uploaded again right now.
    /// </summary>
    public async Task<IReadOnlyList<FailedUpload>> GetFailedUploadsAsync()
    {
        IReadOnlyList<FailedUpload> failedUploads = await _store.GetFailedUploadsAsync();

        lock (_lock)
            return LeaveOutBeingUploaded(failedUploads);
    }

    /// <summary>
    /// The kept failed uploads as reviewed mods, with the user's edits, to review and upload again. First the drafts they
    /// left on <paramref name="api"/> are dropped, as those hold the mods' names there; without a mod server (null) they
    /// stay, and are dropped on a later check.
    /// </summary>
    public async Task<IReadOnlyList<ReviewedMod>> CheckAgainAsync(DiscoveredApi? api)
    {
        await _gate.WaitAsync();
        try
        {
            if (api is not null)
            {
                foreach (FailedUpload failedUpload in await GetFailedUploadsAsync())
                {
                    if (failedUpload.LeftDraftId is Guid leftDraftId && await TryDropDraftAsync(api, leftDraftId))
                        await _store.ClearLeftDraftAsync(failedUpload.Id);
                }
            }

            IReadOnlyList<FailedUpload> keptFailedUploads = await _store.GetFailedUploadsAsync();

            lock (_lock)
                return RestoreWaiting(keptFailedUploads);
        }
        finally
        {
            _gate.Release();
        }
    }

    /// <summary>
    /// How the last upload of a mod checked again (<see cref="CheckAgainAsync"/>) ended; null for any other mod.
    /// </summary>
    public ModUploadOutcome? FindLastOutcome(ReviewedMod mod)
    {
        lock (_lock)
            return _failedUploadsByMod.GetValueOrDefault(mod)?.Outcome;
    }

    /// <summary>
    /// Stop keeping the failed upload with this id. A draft it left on the mod server stays there, among the unfinished
    /// uploads.
    /// </summary>
    public async Task ForgetAsync(Guid failedUploadId)
    {
        await _store.RemoveAsync(failedUploadId);

        _eventBus.Publish(new FailedUploadsChanged());
    }

    /// <summary>
    /// An upload of <paramref name="mods"/> to <paramref name="api"/> starts: the failed uploads that mods checked again
    /// came from are not listed or checked again until it ends (<see cref="KeepAsync"/>). The drafts they left on the mod
    /// server that are still there (it could not be reached when they were checked again) are dropped first, as those hold
    /// the mods' names there.
    /// </summary>
    public async Task UploadingAsync(DiscoveredApi api, IReadOnlyList<ReviewedMod> mods)
    {
        List<(ReviewedMod Mod, FailedUpload FailedUpload)> checkedAgainMods = [];
        lock (_lock)
        {
            foreach (ReviewedMod mod in mods)
            {
                if (_failedUploadsByMod.TryGetValue(mod, out FailedUpload? failedUpload) && _failedUploadIdsBeingUploaded.Add(failedUpload.Id))
                    checkedAgainMods.Add((mod, failedUpload));
            }
        }

        if (checkedAgainMods.Count == 0)
            return;

        _eventBus.Publish(new FailedUploadsChanged());

        foreach ((ReviewedMod mod, FailedUpload failedUpload) in checkedAgainMods)
        {
            if (failedUpload.LeftDraftId is not Guid leftDraftId || !await TryDropDraftAsync(api, leftDraftId))
                continue;

            await _store.ClearLeftDraftAsync(failedUpload.Id);
            lock (_lock)
                _failedUploadsByMod[mod] = failedUpload.WithoutLeftDraft();
        }
    }

    /// <summary>
    /// Keep the mods of an upload that ended whose upload failed, and stop keeping the failed uploads that mods checked
    /// again came from. A mod checked again that fails once more keeps the draft its earlier failure left, when the
    /// mod server could not drop it. A mod of <paramref name="mods"/> without a result (the upload stopped before it)
    /// keeps its failed upload, which is listed again.
    /// </summary>
    public async Task KeepAsync(IReadOnlyList<ReviewedMod> mods, IReadOnlyList<ModUploadResult> results)
    {
        await _gate.WaitAsync();
        try
        {
            List<FailedUpload> failedUploads = [];
            List<Guid> uploadedIds = [];
            lock (_lock)
            {
                foreach (ModUploadResult result in results)
                {
                    FailedUpload? checkedAgain = _failedUploadsByMod.GetValueOrDefault(result.Mod);
                    if (result.Outcome != ModUploadOutcome.Uploaded)
                        failedUploads.Add(FailedUpload.Factory.Create(result, checkedAgain));
                    else if (checkedAgain is not null)
                        uploadedIds.Add(checkedAgain.Id);
                }
            }

            try
            {
                await _store.SaveAsync(failedUploads, uploadedIds);
            }
            finally
            {
                lock (_lock)
                    ForgetCheckedAgain(mods);
            }
        }
        finally
        {
            _gate.Release();
        }

        _eventBus.Publish(new FailedUploadsChanged());
    }

    // A draft that is gone already counts as dropped.
    private async Task<bool> TryDropDraftAsync(DiscoveredApi api, Guid draftId)
    {
        try
        {
            await _modDraftClient.CancelAsync(api, draftId, CancellationToken.None);
            return true;
        }
        catch (ModDraftRefusedException exception) when (exception.Refusal == ModDraftRefusal.NotFound)
        {
            return true;
        }
        catch (Exception exception) when (exception is ModDraftRefusedException or HttpRequestException or TaskCanceledException or JsonException)
        {
            return false;
        }
    }

    private List<FailedUpload> LeaveOutBeingUploaded(IReadOnlyList<FailedUpload> failedUploads)
    {
        IEnumerable<FailedUpload> query =
            from failedUpload in failedUploads
            where !_failedUploadIdsBeingUploaded.Contains(failedUpload.Id)
            select failedUpload;

        return query.ToList();
    }

    // The mods of an earlier check that were never uploaded (its review was cancelled) are replaced by these.
    private List<ReviewedMod> RestoreWaiting(IReadOnlyList<FailedUpload> keptFailedUploads)
    {
        IEnumerable<ReviewedMod> notUploadingQuery =
            from pair in _failedUploadsByMod
            where !_failedUploadIdsBeingUploaded.Contains(pair.Value.Id)
            select pair.Key;

        List<ReviewedMod> notUploadingMods = notUploadingQuery.ToList();

        foreach (ReviewedMod notUploadingMod in notUploadingMods)
            _failedUploadsByMod.Remove(notUploadingMod);

        List<ReviewedMod> mods = [];
        foreach (FailedUpload failedUpload in LeaveOutBeingUploaded(keptFailedUploads))
        {
            ReviewedMod mod = failedUpload.Restore();
            _failedUploadsByMod[mod] = failedUpload;
            mods.Add(mod);
        }

        return mods;
    }

    private void ForgetCheckedAgain(IReadOnlyList<ReviewedMod> mods)
    {
        foreach (ReviewedMod mod in mods)
        {
            if (_failedUploadsByMod.Remove(mod, out FailedUpload? failedUpload))
                _failedUploadIdsBeingUploaded.Remove(failedUpload.Id);
        }
    }
}
