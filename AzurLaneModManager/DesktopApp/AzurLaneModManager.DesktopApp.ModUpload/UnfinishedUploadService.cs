using System.Text.Json;
using AzurLaneModManager.ApiContract.Discovery;
using AzurLaneModManager.DesktopApp.ApiIntegration.Clients;
using AzurLaneModManager.Events;
using AzurLaneModManager.Mods;
using AzurLaneModManager.Mods.Drafts;

namespace AzurLaneModManager.DesktopApp.ModUpload;

/// <summary>
/// The uploads a mod server holds as drafts that were never committed (an upload the app could not finish, or one that was
/// stopped): lists them, but for the drafts of an upload that runs now and those a failed upload kept on this PC goes on
/// with, and drops them. Publishes <see cref="UnfinishedUploadsChanged"/> when one is dropped.
/// </summary>
public sealed class UnfinishedUploadService
{
    private readonly ModDraftClient _modDraftClient;
    private readonly FailedUploadService _failedUploadService;
    private readonly IEventBus _eventBus;
    private readonly Lock _lock = new Lock();
    // The drafts of the uploads that run now, from before they start until they end: theirs, not uploads left unfinished.
    private readonly HashSet<Guid> _uploadingDraftIds = [];

    public UnfinishedUploadService(ModDraftClient modDraftClient, FailedUploadService failedUploadService, IEventBus eventBus)
    {
        _modDraftClient = modDraftClient;
        _failedUploadService = failedUploadService;
        _eventBus = eventBus;
    }

    /// <summary>
    /// The unfinished uploads on <paramref name="api"/>, the one active last first: not the drafts of the failed uploads
    /// kept on this PC, which are uploaded again from there.
    /// </summary>
    /// <exception cref="HttpRequestException">The mod server could not be reached, or failed.</exception>
    /// <exception cref="TaskCanceledException">The mod server did not answer in time.</exception>
    /// <exception cref="JsonException">The answer was not a list of drafts.</exception>
    public async Task<IReadOnlyList<ModDraft>> GetUnfinishedUploadsAsync(DiscoveredApi api)
    {
        // An upload that ends while the drafts are read may have committed its draft by then, so a draft of an upload that
        // ran when the read started stays out too.
        HashSet<Guid> uploadingBeforeReading;
        lock (_lock)
            uploadingBeforeReading = new HashSet<Guid>(_uploadingDraftIds);

        IReadOnlyList<ModDraft> drafts = await _modDraftClient.GetDraftsAsync(api, CancellationToken.None);
        IReadOnlyDictionary<Guid, Guid> leftDraftIds = await _failedUploadService.GetLeftDraftsAsync(api);
        HashSet<Guid> keptDraftIds = leftDraftIds.Values.ToHashSet();

        lock (_lock)
        {
            IEnumerable<ModDraft> query =
                from draft in drafts
                where !keptDraftIds.Contains(draft.Id)
                where !uploadingBeforeReading.Contains(draft.Id)
                where !_uploadingDraftIds.Contains(draft.Id)
                select draft;

            return query.ToList();
        }
    }

    /// <summary>
    /// Drop the draft with <paramref name="draftId"/> from <paramref name="api"/>: the mod server deletes what had arrived,
    /// and its name is free again. A draft that is gone already counts as dropped. Returns false when the mod server did not
    /// drop it (it could not be reached, or the draft is being committed).
    /// </summary>
    public async Task<bool> TryDropAsync(DiscoveredApi api, Guid draftId)
    {
        try
        {
            await _modDraftClient.CancelAsync(api, draftId, CancellationToken.None);
        }
        catch (ModServerRefusedException exception) when (exception.Refusal == ModServerRefusal.NotFound)
        {
        }
        catch (Exception exception) when (exception is ModServerRefusedException or HttpRequestException or TaskCanceledException or JsonException)
        {
            return false;
        }

        _eventBus.Publish(new UnfinishedUploadsChanged());
        return true;
    }

    /// <summary>
    /// An upload is about to start the draft with <paramref name="draftId"/>: it is not listed until
    /// <see cref="EndUpload"/>.
    /// </summary>
    public void BeginUpload(Guid draftId)
    {
        lock (_lock)
            _uploadingDraftIds.Add(draftId);
    }

    /// <summary>
    /// The upload of the draft with <paramref name="draftId"/> ended; a draft it left is listed again.
    /// </summary>
    public void EndUpload(Guid draftId)
    {
        lock (_lock)
            _uploadingDraftIds.Remove(draftId);
    }
}
