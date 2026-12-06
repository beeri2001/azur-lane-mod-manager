using System.Collections.Concurrent;
using System.Security.Cryptography;
using System.Text.Json;
using AzurLaneModManager.ApiSearch.Discovery;
using AzurLaneModManager.DesktopApp.ApiIntegration.Clients;
using AzurLaneModManager.DesktopApp.Uploads;
using AzurLaneModManager.Events;
using AzurLaneModManager.Importing.Models.Planning;
using AzurLaneModManager.Importing.Models.Reviewing;
using AzurLaneModManager.Mods.Drafts;
using AzurLaneModManager.Mods.Previews;
using AzurLaneModManager.Progress.Steps;
using AzurLaneModManager.Progress;

namespace AzurLaneModManager.DesktopApp.ModUpload;

/// <summary>
/// Uploads reviewed mods to the mod server, one after the other: each as a draft that gets the mod's files and preview from this PC, and a card image created from
///  the preview at the draft's placement, and is then committed, which adds the mod to the library.
/// Each draft gets its id from the app, before it starts, so a draft the mod server opened without its answer arriving is known too.
/// A mod that fails does not stop the others; it is kept with its draft to check again (<see cref="FailedUploadService"/>), and its next upload goes on with that
///  draft: it gets the mod's details as they are now, and only the files that did not arrive or that differ on this PC from what arrived (their SHA-256), and the
///  preview and card image again.
/// The upload reports one progress step per mod, and publishes <see cref="ModsUploaded"/> when it ends.
/// </summary>
public sealed class ModUploadService
{
    private readonly ModDraftClient _modDraftClient;
    private readonly ICardImageCreator _cardImageCreator;
    private readonly IProgressService _progressService;
    private readonly IEventBus _eventBus;
    private readonly FailedUploadService _failedUploadService;
    private readonly UnfinishedUploadService _unfinishedUploadService;
    // The names of the mods being uploaded, by the id their progress step carries, for the progress window.
    private readonly ConcurrentDictionary<Guid, string> _modNamesByStepId = new ConcurrentDictionary<Guid, string>();
    private int _runningUploadCount;

    public ModUploadService(ModDraftClient modDraftClient, ICardImageCreator cardImageCreator, IProgressService progressService, IEventBus eventBus, FailedUploadService failedUploadService, UnfinishedUploadService unfinishedUploadService)
    {
        _modDraftClient = modDraftClient;
        _cardImageCreator = cardImageCreator;
        _progressService = progressService;
        _eventBus = eventBus;
        _failedUploadService = failedUploadService;
        _unfinishedUploadService = unfinishedUploadService;
    }

    /// <summary>
    /// Whether mods are being uploaded right now.
    /// </summary>
    public bool IsUploading => Volatile.Read(ref _runningUploadCount) > 0;

    /// <summary>
    /// Upload <paramref name="mods"/> to <paramref name="api"/>, in their order.
    /// Returns how each upload ended, in the same order; the same results are published as <see cref="ModsUploaded"/>, also when something unexpected stops the upload
    ///  (then with the mods done before it).
    /// </summary>
    public async Task<IReadOnlyList<ModUploadResult>> UploadAsync(DiscoveredApi api, IReadOnlyList<ReviewedMod> mods)
    {
        List<ModUploadResult> results = [];
        List<Guid> stepIds = [];
        List<Guid> draftIds = [];
        using ProgressOperation operation = _progressService.StartOperation(ModUploadProgressKind.Upload);
        Interlocked.Increment(ref _runningUploadCount);
        try
        {
            List<ProgressStep> steps = [];
            foreach (ReviewedMod mod in mods)
            {
                Guid stepId = Guid.NewGuid();
                _modNamesByStepId[stepId] = mod.Draft.Name.Trim();
                stepIds.Add(stepId);
                steps.Add(operation.AddStep(stepId));
            }

            await _failedUploadService.UploadingAsync(mods);
            IReadOnlyDictionary<Guid, Guid> leftDraftIds = await _failedUploadService.GetLeftDraftsAsync(api);
            List<bool> continuesDraft = [];
            foreach (ReviewedMod mod in mods)
            {
                bool isLeft = leftDraftIds.TryGetValue(mod.ProposedMod.Id, out Guid leftDraftId);
                Guid draftId = isLeft ? leftDraftId : Guid.NewGuid();
                _unfinishedUploadService.BeginUpload(draftId);
                draftIds.Add(draftId);
                continuesDraft.Add(isLeft);
            }

            IReadOnlyDictionary<Guid, ModDraft> serverDrafts = continuesDraft.Contains(true) ? await ReadDraftsAsync(api) : new Dictionary<Guid, ModDraft>();

            for (int index = 0; index < mods.Count; index++)
            {
                ProgressStep step = steps[index];
                Guid draftId = draftIds[index];
                step.Start();
                ModUploadResult result = await UploadModAsync(api, mods[index], draftId, continuesDraft[index], serverDrafts.GetValueOrDefault(draftId));
                step.Finish();
                results.Add(result);
                await _failedUploadService.KeepResultAsync(api, result);
            }
        }
        finally
        {
            foreach (Guid stepId in stepIds)
                _modNamesByStepId.TryRemove(stepId, out _);

            try
            {
                // The mods committed so far are in the library, whatever happened after them; the failed ones are kept to check again.
                _eventBus.Publish(new ModsUploaded(results));
                await _failedUploadService.KeepAsync(api, mods, results);
            }
            finally
            {
                // Only now that a failed mod's draft is kept with it: it is not an unfinished upload in between.
                foreach (Guid draftId in draftIds)
                    _unfinishedUploadService.EndUpload(draftId);

                Interlocked.Decrement(ref _runningUploadCount);
            }
        }

        return results;
    }

    /// <summary>
    /// The name of the mod whose upload is the progress step with this id, while it is being uploaded; null otherwise.
    /// </summary>
    public string? FindModName(Guid stepId) =>
        _modNamesByStepId.GetValueOrDefault(stepId);

    // Nothing cancels an upload: a TaskCanceledException from the client means the mod server did not answer in time.
    // A mod that continues the draft its failed upload left (leftDraft as the mod server listed it, or null when it could not be read) changes that draft's details;
    //  when the draft is gone, a new one starts under its id.
    // A draft that started is kept when the upload fails.
    private async Task<ModUploadResult> UploadModAsync(DiscoveredApi api, ReviewedMod mod, Guid draftId, bool continuesDraft, ModDraft? leftDraft)
    {
        mod.TrimDraft();

        // The preview is read before the draft starts, as the draft says whether a card image follows: a preview Windows cannot read as an image gets none.
        byte[]? preview;
        byte[]? cardImage;
        try
        {
            string? previewPath = mod.ProposedMod.PreviewImagePath;
            preview = previewPath is null ? null : await File.ReadAllBytesAsync(previewPath);
            cardImage = preview is null ? null : await _cardImageCreator.CreateAsync(preview, mod.Draft.PreviewPlacement);
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException or ArgumentException or NotSupportedException)
        {
            return new ModUploadResult(mod, ModUploadOutcome.FileUnreadable, null);
        }

        mod.Draft.HasCardImage = cardImage is not null;

        bool isDraftKept = continuesDraft;
        try
        {
            if (continuesDraft)
                isDraftKept = await TryChangeDraftAsync(api, draftId, mod.Draft);

            if (!isDraftKept)
            {
                leftDraft = null;
                await _modDraftClient.StartAsync(api, draftId, mod.Draft, CancellationToken.None);
            }
        }
        catch (ModServerRefusedException exception) when (exception.Refusal == ModServerRefusal.Conflict)
        {
            // A draft that is gone may have been committed by the last upload, whose answer then never arrived.
            if (continuesDraft && !isDraftKept && await IsCommittedAsync(api, draftId))
                return new ModUploadResult(mod, ModUploadOutcome.Uploaded, null);

            return new ModUploadResult(mod, ModUploadOutcome.NameTaken, isDraftKept ? draftId : null);
        }
        // The mod server may have opened the draft without its answer arriving.
        catch (Exception exception) when (IsServerFailure(exception))
        {
            return new ModUploadResult(mod, ModUploadOutcome.Failed, draftId);
        }

        try
        {
            await SendFilesAsync(api, draftId, mod, leftDraft, preview, cardImage);
            await _modDraftClient.CommitAsync(api, draftId, CancellationToken.None);
            return new ModUploadResult(mod, ModUploadOutcome.Uploaded, null);
        }
        // Before the files' catch: a connection lost while an answer is read is an IOException too (HttpIOException).
        catch (Exception exception) when (IsServerFailure(exception))
        {
            return new ModUploadResult(mod, ModUploadOutcome.Failed, draftId);
        }
        // A path that cannot be opened at all (ArgumentException, NotSupportedException) counts as a file not read too.
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException or ArgumentException or NotSupportedException)
        {
            return new ModUploadResult(mod, ModUploadOutcome.FileUnreadable, draftId);
        }
    }

    // Returns false when the draft is gone (committed, or dropped elsewhere).
    private async Task<bool> TryChangeDraftAsync(DiscoveredApi api, Guid draftId, ModDraftStart start)
    {
        try
        {
            await _modDraftClient.UpdateAsync(api, draftId, start, CancellationToken.None);
            return true;
        }
        catch (ModServerRefusedException exception) when (exception.Refusal == ModServerRefusal.NotFound)
        {
            return false;
        }
    }

    // Not knowing counts as not there: the mod is then kept as not uploaded, to check again.
    private async Task<bool> IsCommittedAsync(DiscoveredApi api, Guid draftId)
    {
        try
        {
            return await _modDraftClient.IsCommittedAsync(api, draftId, CancellationToken.None);
        }
        catch (Exception exception) when (IsServerFailure(exception))
        {
            return false;
        }
    }

    // A file that arrived for leftDraft is sent again only when it differs on this PC now.
    private async Task SendFilesAsync(DiscoveredApi api, Guid draftId, ReviewedMod mod, ModDraft? leftDraft, byte[]? preview, byte[]? cardImage)
    {
        Dictionary<string, string> arrivedHashes = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        foreach (ModDraftFile arrivedFile in leftDraft?.Files ?? [])
        {
            if (arrivedFile.ContentHash is not null)
                arrivedHashes[arrivedFile.TargetPath] = arrivedFile.ContentHash;
        }

        foreach (ProposedFile file in mod.Files)
        {
            string targetPath = file.TargetPath!;
            if (arrivedHashes.TryGetValue(targetPath, out string? arrivedHash) && string.Equals(await HashFileAsync(file.SourcePath), arrivedHash, StringComparison.OrdinalIgnoreCase))
                continue;

            await using FileStream content = File.OpenRead(file.SourcePath);
            await _modDraftClient.UploadFileAsync(api, draftId, targetPath, content, CancellationToken.None);
        }

        Dictionary<string, string> arrivedUnusedHashes = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        foreach (ModDraftUnusedFile arrivedFile in leftDraft?.UnusedFiles ?? [])
        {
            if (arrivedFile.ContentHash is not null)
                arrivedUnusedHashes[arrivedFile.Path] = arrivedFile.ContentHash;
        }

        foreach (string unusedFilePath in mod.Draft.UnusedFilePaths)
        {
            string sourcePath = mod.ProposedMod.GetUnusedFileSourcePath(unusedFilePath);
            if (arrivedUnusedHashes.TryGetValue(unusedFilePath, out string? arrivedHash) && string.Equals(await HashFileAsync(sourcePath), arrivedHash, StringComparison.OrdinalIgnoreCase))
                continue;

            await using FileStream content = File.OpenRead(sourcePath);
            await _modDraftClient.UploadUnusedFileAsync(api, draftId, unusedFilePath, content, CancellationToken.None);
        }

        if (preview is not null)
            await _modDraftClient.UploadPreviewAsync(api, draftId, new MemoryStream(preview), CancellationToken.None);

        if (cardImage is not null)
            await _modDraftClient.UploadCardImageAsync(api, draftId, new MemoryStream(cardImage), CancellationToken.None);
    }

    // Without the list every file is sent again: that only takes longer.
    private async Task<IReadOnlyDictionary<Guid, ModDraft>> ReadDraftsAsync(DiscoveredApi api)
    {
        try
        {
            IReadOnlyList<ModDraft> drafts = await _modDraftClient.GetDraftsAsync(api, CancellationToken.None);

            return drafts.ToDictionary(draft => draft.Id);
        }
        catch (Exception exception) when (IsServerFailure(exception))
        {
            return new Dictionary<Guid, ModDraft>();
        }
    }

    private static async Task<string> HashFileAsync(string path)
    {
        await using FileStream content = File.OpenRead(path);

        return Convert.ToHexStringLower(await SHA256.HashDataAsync(content));
    }

    private static bool IsServerFailure(Exception exception) =>
        exception is ModServerRefusedException or HttpRequestException or HttpIOException or TaskCanceledException or JsonException;
}
