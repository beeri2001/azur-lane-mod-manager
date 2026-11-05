using System.Text.Json;
using AzurLaneModManager.ApiContract.Discovery;
using AzurLaneModManager.DesktopApp.ApiIntegration.Clients;
using AzurLaneModManager.DesktopApp.ModEditing.Details;
using AzurLaneModManager.DesktopApp.ModEditing.Events;
using AzurLaneModManager.DesktopApp.ModEditing.Results;
using AzurLaneModManager.Events;
using AzurLaneModManager.Mods;
using AzurLaneModManager.Mods.Edits;
using AzurLaneModManager.Mods.Previews;
using AzurLaneModManager.Progress;

namespace AzurLaneModManager.DesktopApp.ModEditing;

/// <summary>
/// Saves edits of mods on the mod server (<see cref="ModEditClient"/>), saves them as a new mod, adds a tag to several
/// mods and deletes mods; it publishes <see cref="ModEdited"/>, <see cref="ModCopied"/>, <see cref="ModsEdited"/> and
/// <see cref="ModsDeleted"/> when one of them is done.
/// The files and the preview that change are sent from this PC, reported as progress, one step per file; a new preview
/// goes with a card image created from it (<see cref="ICardImageCreator"/>). An edit that
/// did not get through is cancelled, so the mod stays as it was; one the mod server could not be told to cancel would
/// make it refuse the next edit of the mod, so it is cancelled before that edit starts.
/// </summary>
public sealed class ModEditService
{
    private readonly ModEditClient _modEditClient;
    private readonly ICardImageCreator _cardImageCreator;
    private readonly IProgressService _progressService;
    private readonly IEventBus _eventBus;
    private readonly Lock _lock = new Lock();
    // The mods whose edit this app started and could not cancel: the mod server keeps such an edit until it restarts.
    private readonly HashSet<Guid> _modIdsWithLeftEdit = [];

    public ModEditService(ModEditClient modEditClient, ICardImageCreator cardImageCreator, IProgressService progressService, IEventBus eventBus)
    {
        _modEditClient = modEditClient;
        _cardImageCreator = cardImageCreator;
        _progressService = progressService;
        _eventBus = eventBus;
    }

    /// <summary>
    /// Save <paramref name="details"/> on <paramref name="api"/>: the mod gets them with a new revision, its files as
    /// <paramref name="details"/> has them, and its preview kept, replaced or removed.
    /// </summary>
    /// <exception cref="InvalidOperationException">A gained file is unusable (<see cref="EditedModDetails.FindFileProblems"/>).</exception>
    public async Task<ModEditResult> SaveAsync(DiscoveredApi api, EditedModDetails details)
    {
        ModEditStart start = details.ToEditStart();
        ModEditResult result = await EditAsync(api, details.Mod.Id, start, details);
        if (result.EditedMod is not null)
            _eventBus.Publish(new ModEdited(result.EditedMod));

        return result;
    }

    /// <summary>
    /// Save how <paramref name="mod"/>'s preview is placed (the preview editor's crop and zoom) on <paramref name="api"/>,
    /// with a new card image created from <paramref name="preview"/>, the mod's preview image file, at the new crop; the
    /// rest of the mod stays as it is. When the preview is not an image that can be read, the mod's card image is
    /// removed, so its cards show the whole preview.
    /// </summary>
    public async Task<ModEditResult> SavePlacementAsync(DiscoveredApi api, Mod mod, ModPreviewPlacement placement, byte[] preview)
    {
        EditedModDetails details = new EditedModDetails(mod);
        ModEditStart start = details.ToEditStart();
        start.PreviewPlacement = placement.Copy();

        byte[]? cardImage = await _cardImageCreator.CreateAsync(preview, placement);
        start.CardImageChange = cardImage is not null ? ModPreviewChange.Replace : ModPreviewChange.Remove;

        ModEditResult result = await SendEditAsync(api, mod.Id, start, details, null, cardImage);
        if (result.EditedMod is not null)
            _eventBus.Publish(new ModEdited(result.EditedMod));

        return result;
    }

    /// <summary>
    /// Save <paramref name="details"/> on <paramref name="api"/> as a new mod: the mod is copied under the details' name,
    /// which must not be taken, and the copy edited to the rest of the details; the mod itself stays as it was. When
    /// editing the copy does not get through, the copy is deleted again.
    /// </summary>
    /// <exception cref="InvalidOperationException">A gained file is unusable (<see cref="EditedModDetails.FindFileProblems"/>).</exception>
    public async Task<ModEditResult> SaveAsNewAsync(DiscoveredApi api, EditedModDetails details)
    {
        ModEditStart start = details.ToEditStart();
        Mod copy;
        try
        {
            copy = await _modEditClient.DuplicateAsync(api, details.Mod.Id, start.Name, CancellationToken.None);
        }
        catch (ModServerRefusedException exception) when (exception.Refusal == ModServerRefusal.Conflict)
        {
            return new ModEditResult(ModEditOutcome.Refused, null);
        }
        catch (ModServerRefusedException exception) when (exception.Refusal == ModServerRefusal.NotFound)
        {
            return new ModEditResult(ModEditOutcome.ModGone, null);
        }
        // The copy may have been created without the answer arriving; the library shows it once it reads the catalog again.
        catch (Exception exception) when (IsServerFailure(exception))
        {
            return new ModEditResult(ModEditOutcome.Failed, null);
        }

        // The copy has the name already, so only other changes need an edit.
        bool hasOtherChanges = details.FindChanges().Any(field => field != ModDetailsField.Name);
        ModEditResult result = hasOtherChanges ? await EditAsync(api, copy.Id, start, details) : new ModEditResult(ModEditOutcome.Saved, copy);
        if (result.EditedMod is not null)
        {
            _eventBus.Publish(new ModCopied(result.EditedMod));
            return result;
        }

        if (await TryDeleteAsync(api, copy.Id))
            return result;

        _eventBus.Publish(new ModCopied(copy));
        return new ModEditResult(ModEditOutcome.CopyLeft, null);
    }

    /// <summary>
    /// Delete the mod with <paramref name="modId"/> on <paramref name="api"/>: its files and its catalog entry. A mod that
    /// is gone already counts as deleted.
    /// </summary>
    public async Task<ModDeleteOutcome> DeleteAsync(DiscoveredApi api, Guid modId)
    {
        ModDeleteOutcome outcome = await DeleteModAsync(api, modId);
        if (outcome == ModDeleteOutcome.Deleted)
            _eventBus.Publish(new ModsDeleted([modId]));

        return outcome;
    }

    /// <summary>
    /// Delete the mods with <paramref name="modIds"/> on <paramref name="api"/>, one after the other, as
    /// <see cref="DeleteAsync(DiscoveredApi, Guid)"/> does, reported as progress one step per mod; one that cannot be
    /// deleted does not stop the others.
    /// </summary>
    public async Task<ModBatchResult> DeleteAsync(DiscoveredApi api, IReadOnlyList<Guid> modIds)
    {
        List<Guid> deletedIds = [];
        using (ProgressOperation operation = _progressService.StartOperation(ModEditProgressKind.Delete))
        {
            List<ProgressStep> steps = AddModSteps(operation, modIds);
            for (int index = 0; index < modIds.Count; index++)
            {
                Guid modId = modIds[index];
                ProgressStep step = steps[index];
                step.Start();
                if (await DeleteModAsync(api, modId) == ModDeleteOutcome.Deleted)
                    deletedIds.Add(modId);

                step.Finish();
            }
        }

        if (deletedIds.Count > 0)
            _eventBus.Publish(new ModsDeleted(deletedIds));

        return new ModBatchResult(deletedIds.Count, modIds.Count - deletedIds.Count);
    }

    /// <summary>
    /// Add <paramref name="tag"/> to each of <paramref name="mods"/> on <paramref name="api"/>, one edit per mod, reported
    /// as progress one step per mod; a mod that has the tag already, in any letter case, is left as it is and counts as
    /// done. One that cannot be changed does not stop the others.
    /// </summary>
    /// <exception cref="ArgumentException"><paramref name="tag"/> is empty or only spaces.</exception>
    public async Task<ModBatchResult> AddTagAsync(DiscoveredApi api, IReadOnlyList<Mod> mods, string tag)
    {
        string trimmedTag = tag.Trim();
        if (trimmedTag.Length == 0)
            throw new ArgumentException("A tag needs a name.", nameof(tag));

        List<Mod> editedMods = [];
        int failedCount = 0;
        using (ProgressOperation operation = _progressService.StartOperation(ModEditProgressKind.AddTag))
        {
            IEnumerable<Guid> modIdQuery =
                from mod in mods
                select mod.Id;

            List<Guid> modIds = modIdQuery.ToList();
            List<ProgressStep> steps = AddModSteps(operation, modIds);
            for (int index = 0; index < mods.Count; index++)
            {
                Mod mod = mods[index];
                ProgressStep step = steps[index];
                step.Start();
                EditedModDetails details = new EditedModDetails(mod);
                if (!details.Tags.Contains(trimmedTag, StringComparer.OrdinalIgnoreCase))
                {
                    details.Tags.Add(trimmedTag);
                    ModEditResult result = await EditAsync(api, mod.Id, details.ToEditStart(), details);
                    if (result.EditedMod is null)
                        failedCount++;
                    else
                        editedMods.Add(result.EditedMod);
                }

                step.Finish();
            }
        }

        if (editedMods.Count > 0)
            _eventBus.Publish(new ModsEdited(editedMods));

        return new ModBatchResult(mods.Count - failedCount, failedCount);
    }

    private static List<ProgressStep> AddModSteps(ProgressOperation operation, IReadOnlyList<Guid> modIds)
    {
        IEnumerable<ProgressStep> query =
            from modId in modIds
            select operation.AddStep(modId);

        return query.ToList();
    }

    // Deletes the mod without telling the app.
    private async Task<ModDeleteOutcome> DeleteModAsync(DiscoveredApi api, Guid modId)
    {
        try
        {
            await _modEditClient.DeleteAsync(api, modId, CancellationToken.None);
        }
        catch (ModServerRefusedException exception) when (exception.Refusal == ModServerRefusal.NotFound)
        {
            // Deleted elsewhere meanwhile: the mod is gone, as asked.
        }
        catch (ModServerRefusedException exception) when (exception.Refusal == ModServerRefusal.Conflict)
        {
            return ModDeleteOutcome.InUse;
        }
        catch (Exception exception) when (IsServerFailure(exception))
        {
            return ModDeleteOutcome.Failed;
        }

        return ModDeleteOutcome.Deleted;
    }

    // Edits the mod with modId to start, sending the files and the preview of details that change.
    private async Task<ModEditResult> EditAsync(DiscoveredApi api, Guid modId, ModEditStart start, EditedModDetails details)
    {
        // A new preview gets a card image of its own, centred as the edit places it; it is created before the edit
        // starts, which says whether one follows, and a preview Windows cannot read as an image gets none.
        byte[]? preview;
        byte[]? cardImage;
        try
        {
            string? previewPath = details.PreviewChange == ModPreviewChange.Replace ? details.PreviewSourcePath : null;
            preview = previewPath is null ? null : await File.ReadAllBytesAsync(previewPath);
            cardImage = preview is null ? null : await _cardImageCreator.CreateAsync(preview, start.PreviewPlacement);
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException or ArgumentException or NotSupportedException)
        {
            return new ModEditResult(ModEditOutcome.FileUnreadable, null);
        }

        if (cardImage is not null)
            start.CardImageChange = ModPreviewChange.Replace;

        return await SendEditAsync(api, modId, start, details, preview, cardImage);
    }

    // Edits the mod with modId to start: the files of details that change, the new preview and the new card image.
    private async Task<ModEditResult> SendEditAsync(DiscoveredApi api, Guid modId, ModEditStart start, EditedModDetails details, byte[]? preview, byte[]? cardImage)
    {
        // Nothing cancels a save: a TaskCanceledException from the client means the mod server did not answer in time.
        await CancelLeftEditAsync(api, modId);

        try
        {
            await _modEditClient.StartAsync(api, modId, start, CancellationToken.None);
        }
        catch (ModServerRefusedException exception) when (exception.Refusal == ModServerRefusal.Conflict)
        {
            return new ModEditResult(ModEditOutcome.Refused, null);
        }
        catch (ModServerRefusedException exception) when (exception.Refusal == ModServerRefusal.NotFound)
        {
            return new ModEditResult(ModEditOutcome.ModGone, null);
        }
        // The mod server may have started the edit without its answer arriving.
        catch (Exception exception) when (IsServerFailure(exception))
        {
            await CancelEditAsync(api, modId);
            return new ModEditResult(ModEditOutcome.Failed, null);
        }

        try
        {
            await SendFilesAsync(api, modId, details, preview, cardImage);
            Mod editedMod = await _modEditClient.CommitAsync(api, modId, CancellationToken.None);
            return new ModEditResult(ModEditOutcome.Saved, editedMod);
        }
        // The mod was deleted meanwhile, which ended the edit.
        catch (ModServerRefusedException exception) when (exception.Refusal == ModServerRefusal.NotFound)
        {
            return new ModEditResult(ModEditOutcome.ModGone, null);
        }
        // The name was taken meanwhile.
        catch (ModServerRefusedException exception) when (exception.Refusal == ModServerRefusal.Conflict)
        {
            await CancelEditAsync(api, modId);
            return new ModEditResult(ModEditOutcome.Refused, null);
        }
        // Before the files' catch: a connection lost while an answer is read is an IOException too (HttpIOException).
        catch (Exception exception) when (IsServerFailure(exception))
        {
            await CancelEditAsync(api, modId);
            return new ModEditResult(ModEditOutcome.Failed, null);
        }
        // A path that cannot be opened at all (ArgumentException, NotSupportedException) counts as a file not read too.
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException or ArgumentException or NotSupportedException)
        {
            await CancelEditAsync(api, modId);
            return new ModEditResult(ModEditOutcome.FileUnreadable, null);
        }
    }

    // The files with new content, then the unused files with new content, then the new preview and card image in one
    // step; an edit that sends nothing reports no progress.
    private async Task SendFilesAsync(DiscoveredApi api, Guid modId, EditedModDetails details, byte[]? preview, byte[]? cardImage)
    {
        IEnumerable<EditedModFile> sentFileQuery =
            from file in details.Files
            where file.SourcePath is not null
            select file;

        IEnumerable<EditedUnusedFile> sentUnusedFileQuery =
            from file in details.UnusedFiles
            where file.SourcePath is not null
            select file;

        List<EditedModFile> sentFiles = sentFileQuery.ToList();
        List<EditedUnusedFile> sentUnusedFiles = sentUnusedFileQuery.ToList();
        bool sendsImages = preview is not null || cardImage is not null;
        if (sentFiles.Count == 0 && sentUnusedFiles.Count == 0 && !sendsImages)
            return;

        using ProgressOperation operation = _progressService.StartOperation(ModEditProgressKind.Save, modId);
        List<ProgressStep> fileSteps = [];
        foreach (EditedModFile file in sentFiles)
            fileSteps.Add(operation.AddStep(modId, file.TargetPath));

        List<ProgressStep> unusedFileSteps = [];
        foreach (EditedUnusedFile file in sentUnusedFiles)
            unusedFileSteps.Add(operation.AddStep(modId, file.Path));

        ProgressStep? previewStep = sendsImages ? operation.AddStep(modId) : null;

        for (int index = 0; index < sentFiles.Count; index++)
        {
            EditedModFile file = sentFiles[index];
            ProgressStep step = fileSteps[index];
            step.Start();
            await using (FileStream content = File.OpenRead(file.SourcePath!))
                await _modEditClient.UploadFileAsync(api, modId, file.TargetPath!, content, CancellationToken.None);

            step.Finish();
        }

        for (int index = 0; index < sentUnusedFiles.Count; index++)
        {
            EditedUnusedFile file = sentUnusedFiles[index];
            ProgressStep step = unusedFileSteps[index];
            step.Start();
            await using (FileStream content = File.OpenRead(file.SourcePath!))
                await _modEditClient.UploadUnusedFileAsync(api, modId, file.Path, content, CancellationToken.None);

            step.Finish();
        }

        if (previewStep is null)
            return;

        previewStep.Start();
        if (preview is not null)
            await _modEditClient.UploadPreviewAsync(api, modId, new MemoryStream(preview), CancellationToken.None);

        if (cardImage is not null)
            await _modEditClient.UploadCardImageAsync(api, modId, new MemoryStream(cardImage), CancellationToken.None);

        previewStep.Finish();
    }

    // Whether the mod is gone: deleted now, or already.
    private async Task<bool> TryDeleteAsync(DiscoveredApi api, Guid modId)
    {
        try
        {
            await _modEditClient.DeleteAsync(api, modId, CancellationToken.None);
            return true;
        }
        catch (ModServerRefusedException exception) when (exception.Refusal == ModServerRefusal.NotFound)
        {
            return true;
        }
        catch (Exception exception) when (IsServerFailure(exception))
        {
            return false;
        }
    }

    // An edit this app could not cancel earlier goes before a new one starts; when it still cannot be cancelled, the new
    // edit is refused as the mod being edited.
    private async Task CancelLeftEditAsync(DiscoveredApi api, Guid modId)
    {
        bool hasLeftEdit;
        lock (_lock)
            hasLeftEdit = _modIdsWithLeftEdit.Contains(modId);

        if (hasLeftEdit)
            await CancelEditAsync(api, modId);
    }

    // An edit that is gone already (committed after all, or lost to a restart) counts as cancelled.
    private async Task CancelEditAsync(DiscoveredApi api, Guid modId)
    {
        bool isCancelled;
        try
        {
            await _modEditClient.CancelAsync(api, modId, CancellationToken.None);
            isCancelled = true;
        }
        catch (ModServerRefusedException exception) when (exception.Refusal == ModServerRefusal.NotFound)
        {
            isCancelled = true;
        }
        catch (Exception exception) when (IsServerFailure(exception))
        {
            isCancelled = false;
        }

        lock (_lock)
        {
            if (isCancelled)
                _modIdsWithLeftEdit.Remove(modId);
            else
                _modIdsWithLeftEdit.Add(modId);
        }
    }

    private static bool IsServerFailure(Exception exception) =>
        exception is ModServerRefusedException or HttpRequestException or HttpIOException or TaskCanceledException or JsonException;
}
