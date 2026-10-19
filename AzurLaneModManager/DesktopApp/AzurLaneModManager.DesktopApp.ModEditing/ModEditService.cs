using System.Text.Json;
using AzurLaneModManager.ApiContract.Discovery;
using AzurLaneModManager.DesktopApp.ApiIntegration;
using AzurLaneModManager.Events;
using AzurLaneModManager.Mods;
using AzurLaneModManager.Progress;

namespace AzurLaneModManager.DesktopApp.ModEditing;

/// <summary>
/// Saves edits of mods on the mod server (<see cref="ModEditClient"/>), and publishes <see cref="ModEdited"/> when one is
/// saved. The files and the preview that change are sent from this PC, reported as progress, one step per file. An edit
/// that did not get through is cancelled, so the mod stays as it was; one the mod server could not be told to cancel
/// would make it refuse the next edit of the mod, so it is cancelled before that edit starts.
/// </summary>
public sealed class ModEditService
{
    private readonly ModEditClient _modEditClient;
    private readonly IProgressService _progressService;
    private readonly IEventBus _eventBus;
    private readonly Lock _lock = new Lock();
    // The mods whose edit this app started and could not cancel: the mod server keeps such an edit until it restarts.
    private readonly HashSet<Guid> _modIdsWithLeftEdit = [];

    public ModEditService(ModEditClient modEditClient, IProgressService progressService, IEventBus eventBus)
    {
        _modEditClient = modEditClient;
        _progressService = progressService;
        _eventBus = eventBus;
    }

    /// <summary>
    /// Save <paramref name="details"/> on <paramref name="api"/>: the mod gets them with a new revision, its files as
    /// <paramref name="details"/> has them, and its preview kept, replaced or removed.
    /// </summary>
    /// <exception cref="InvalidOperationException">A gained file has no game directory yet (<see cref="EditedModDetails.FindFileProblems"/>).</exception>
    public async Task<ModEditResult> SaveAsync(DiscoveredApi api, EditedModDetails details)
    {
        // Nothing cancels a save: a TaskCanceledException from the client means the mod server did not answer in time.
        Guid modId = details.Mod.Id;
        ModEditStart start = details.ToEditStart();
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
            await SendFilesAsync(api, details);
            Mod editedMod = await _modEditClient.CommitAsync(api, modId, CancellationToken.None);
            _eventBus.Publish(new ModEdited(editedMod));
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

    // The files with new content, then the new preview; an edit that sends nothing reports no progress.
    private async Task SendFilesAsync(DiscoveredApi api, EditedModDetails details)
    {
        Guid modId = details.Mod.Id;
        IEnumerable<EditedModFile> sentFileQuery =
            from file in details.Files
            where file.SourcePath is not null
            select file;

        List<EditedModFile> sentFiles = sentFileQuery.ToList();
        string? previewPath = details.PreviewChange == ModPreviewChange.Replace ? details.PreviewSourcePath : null;
        if (sentFiles.Count == 0 && previewPath is null)
            return;

        using ProgressOperation operation = _progressService.StartOperation(ModEditProgressKind.Save, modId);
        List<ProgressStep> fileSteps = [];
        foreach (EditedModFile file in sentFiles)
            fileSteps.Add(operation.AddStep(modId, file.TargetPath));

        ProgressStep? previewStep = previewPath is null ? null : operation.AddStep(modId);

        for (int index = 0; index < sentFiles.Count; index++)
        {
            EditedModFile file = sentFiles[index];
            ProgressStep step = fileSteps[index];
            step.Start();
            await using (FileStream content = File.OpenRead(file.SourcePath!))
                await _modEditClient.UploadFileAsync(api, modId, file.TargetPath!, content, CancellationToken.None);

            step.Finish();
        }

        if (previewPath is null || previewStep is null)
            return;

        previewStep.Start();
        await using (FileStream preview = File.OpenRead(previewPath))
            await _modEditClient.UploadPreviewAsync(api, modId, preview, CancellationToken.None);

        previewStep.Finish();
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
