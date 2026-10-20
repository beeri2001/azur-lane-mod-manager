using System.Collections.Concurrent;
using System.Text.Json;
using AzurLaneModManager.ApiContract.Discovery;
using AzurLaneModManager.DesktopApp.ApiIntegration;
using AzurLaneModManager.DesktopApp.Uploads;
using AzurLaneModManager.Events;
using AzurLaneModManager.Importing.Models.Planning;
using AzurLaneModManager.Importing.Models.Reviewing;
using AzurLaneModManager.Mods;
using AzurLaneModManager.Progress;

namespace AzurLaneModManager.DesktopApp.ModUpload;

/// <summary>
/// Uploads reviewed mods to the mod server, one after the other: each as a draft that gets the mod's files and preview
/// from this PC, and a card image made from the preview (centred, as a new mod's placement is), and is then committed,
/// which adds the mod to the library. Each draft gets its id from the app, before it
/// starts, so a draft the mod server opened without its answer arriving is known too. A mod that fails does not stop the
/// others; its draft is dropped when the mod server can still be reached, and is otherwise left as an unfinished upload.
/// The upload reports one progress step per mod, publishes <see cref="ModsUploaded"/> when it ends, and has the failed
/// mods kept to check again (<see cref="FailedUploadService"/>).
/// </summary>
public sealed class ModUploadService
{
    private readonly ModDraftClient _modDraftClient;
    private readonly ICardImageMaker _cardImageMaker;
    private readonly IProgressService _progressService;
    private readonly IEventBus _eventBus;
    private readonly FailedUploadService _failedUploadService;
    private readonly UnfinishedUploadService _unfinishedUploadService;
    // The names of the mods being uploaded, by the id their progress step carries, for the progress window.
    private readonly ConcurrentDictionary<Guid, string> _modNamesByStepId = new ConcurrentDictionary<Guid, string>();

    public ModUploadService(ModDraftClient modDraftClient, ICardImageMaker cardImageMaker, IProgressService progressService, IEventBus eventBus, FailedUploadService failedUploadService, UnfinishedUploadService unfinishedUploadService)
    {
        _modDraftClient = modDraftClient;
        _cardImageMaker = cardImageMaker;
        _progressService = progressService;
        _eventBus = eventBus;
        _failedUploadService = failedUploadService;
        _unfinishedUploadService = unfinishedUploadService;
    }

    /// <summary>
    /// Upload <paramref name="mods"/> to <paramref name="api"/>, in their order. Returns how each upload ended, in the
    /// same order; the same results are published as <see cref="ModsUploaded"/>, also when something unexpected stops
    /// the upload (then with the mods done before it).
    /// </summary>
    public async Task<IReadOnlyList<ModUploadResult>> UploadAsync(DiscoveredApi api, IReadOnlyList<ReviewedMod> mods)
    {
        List<ModUploadResult> results = [];
        List<Guid> stepIds = [];
        List<Guid> draftIds = [];
        using ProgressOperation operation = _progressService.StartOperation(ModUploadProgressKind.Upload);
        try
        {
            List<ProgressStep> steps = [];
            foreach (ReviewedMod mod in mods)
            {
                Guid stepId = Guid.NewGuid();
                _modNamesByStepId[stepId] = mod.Draft.Name.Trim();
                stepIds.Add(stepId);
                steps.Add(operation.AddStep(stepId));

                Guid draftId = Guid.NewGuid();
                _unfinishedUploadService.BeginUpload(draftId);
                draftIds.Add(draftId);
            }

            await _failedUploadService.UploadingAsync(api, mods);

            for (int index = 0; index < mods.Count; index++)
            {
                ProgressStep step = steps[index];
                step.Start();
                ModUploadResult result = await UploadModAsync(api, mods[index], draftIds[index]);
                step.Finish();
                results.Add(result);
            }
        }
        finally
        {
            foreach (Guid stepId in stepIds)
                _modNamesByStepId.TryRemove(stepId, out _);

            foreach (Guid draftId in draftIds)
                _unfinishedUploadService.EndUpload(draftId);

            // The mods committed so far are in the library, whatever happened after them; the failed ones are kept to
            // check again.
            _eventBus.Publish(new ModsUploaded(results));
            await _failedUploadService.KeepAsync(api, mods, results);
        }

        return results;
    }

    /// <summary>
    /// The name of the mod whose upload is the progress step with this id, while it is being uploaded; null otherwise.
    /// </summary>
    public string? FindModName(Guid stepId) =>
        _modNamesByStepId.GetValueOrDefault(stepId);

    // Nothing cancels an upload: a TaskCanceledException from the client means the mod server did not answer in time.
    private async Task<ModUploadResult> UploadModAsync(DiscoveredApi api, ReviewedMod mod, Guid draftId)
    {
        mod.TrimDraft();

        // The preview is read before the draft starts, as the draft says whether a card image follows: a preview
        // Windows cannot read as an image gets none.
        byte[]? preview;
        byte[]? cardImage;
        try
        {
            string? previewPath = mod.ProposedMod.PreviewImagePath;
            preview = previewPath is null ? null : await File.ReadAllBytesAsync(previewPath);
            cardImage = preview is null ? null : await _cardImageMaker.MakeAsync(preview, new ModPreviewPlacement());
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException or ArgumentException or NotSupportedException)
        {
            return new ModUploadResult(mod, ModUploadOutcome.FileUnreadable, null);
        }

        mod.Draft.HasCardImage = cardImage is not null;

        try
        {
            await _modDraftClient.StartAsync(api, draftId, mod.Draft, CancellationToken.None);
        }
        catch (ModServerRefusedException exception) when (exception.Refusal == ModServerRefusal.Conflict)
        {
            return new ModUploadResult(mod, ModUploadOutcome.NameTaken, null);
        }
        // The mod server may have opened the draft without its answer arriving.
        catch (Exception exception) when (IsServerFailure(exception))
        {
            return new ModUploadResult(mod, ModUploadOutcome.Failed, await DropDraftAsync(api, draftId));
        }

        try
        {
            await SendFilesAsync(api, draftId, mod, preview, cardImage);
            await _modDraftClient.CommitAsync(api, draftId, CancellationToken.None);
            return new ModUploadResult(mod, ModUploadOutcome.Uploaded, null);
        }
        // Before the files' catch: a connection lost while an answer is read is an IOException too (HttpIOException).
        catch (Exception exception) when (IsServerFailure(exception))
        {
            return new ModUploadResult(mod, ModUploadOutcome.Failed, await DropDraftAsync(api, draftId));
        }
        // A path that cannot be opened at all (ArgumentException, NotSupportedException) counts as a file not read too.
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException or ArgumentException or NotSupportedException)
        {
            return new ModUploadResult(mod, ModUploadOutcome.FileUnreadable, await DropDraftAsync(api, draftId));
        }
    }

    private async Task SendFilesAsync(DiscoveredApi api, Guid draftId, ReviewedMod mod, byte[]? preview, byte[]? cardImage)
    {
        foreach (ProposedFile file in mod.Files)
        {
            await using FileStream content = File.OpenRead(file.SourcePath);
            await _modDraftClient.UploadFileAsync(api, draftId, file.TargetPath!, content, CancellationToken.None);
        }

        if (preview is not null)
            await _modDraftClient.UploadPreviewAsync(api, draftId, new MemoryStream(preview), CancellationToken.None);

        if (cardImage is not null)
            await _modDraftClient.UploadCardImageAsync(api, draftId, new MemoryStream(cardImage), CancellationToken.None);
    }

    // What arrived goes; when the mod server cannot be told, the draft stays as an unfinished upload, to be dropped later.
    // Returns the id of the draft left behind, or null.
    private async Task<Guid?> DropDraftAsync(DiscoveredApi api, Guid draftId) =>
        await _unfinishedUploadService.TryDropAsync(api, draftId) ? null : draftId;

    private static bool IsServerFailure(Exception exception) =>
        exception is ModServerRefusedException or HttpRequestException or HttpIOException or TaskCanceledException or JsonException;
}
