using System.Collections.Concurrent;
using System.Text.Json;
using AzurLaneModManager.ApiContract.Discovery;
using AzurLaneModManager.DesktopApp.ApiIntegration;
using AzurLaneModManager.DesktopApp.Uploads;
using AzurLaneModManager.Events;
using AzurLaneModManager.Importing.Models.Planning;
using AzurLaneModManager.Importing.Models.Reviewing;
using AzurLaneModManager.Progress;

namespace AzurLaneModManager.DesktopApp.ModUpload;

/// <summary>
/// Uploads reviewed mods to the mod server, one after the other: each as a draft that gets the mod's files and preview
/// from this PC and is then committed, which adds the mod to the library. A mod that fails does not stop the others; its
/// draft is cancelled when the mod server can still be reached, and is otherwise left as an unfinished upload. The
/// upload reports one progress step per mod, publishes <see cref="ModsUploaded"/> when it ends, and has the failed mods
/// kept to check again (<see cref="FailedUploadService"/>).
/// </summary>
public sealed class ModUploadService
{
    private readonly ModDraftClient _modDraftClient;
    private readonly IProgressService _progressService;
    private readonly IEventBus _eventBus;
    private readonly FailedUploadService _failedUploadService;
    // The names of the mods being uploaded, by the id their progress step carries: a mod has no id of its own until its
    // draft starts.
    private readonly ConcurrentDictionary<Guid, string> _modNamesByStepId = new ConcurrentDictionary<Guid, string>();

    public ModUploadService(ModDraftClient modDraftClient, IProgressService progressService, IEventBus eventBus, FailedUploadService failedUploadService)
    {
        _modDraftClient = modDraftClient;
        _progressService = progressService;
        _eventBus = eventBus;
        _failedUploadService = failedUploadService;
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
        using ProgressOperation operation = _progressService.StartOperation(ModUploadProgressKind.Upload);
        try
        {
            await _failedUploadService.UploadingAsync(api, mods);

            List<ProgressStep> steps = [];
            foreach (ReviewedMod mod in mods)
            {
                Guid stepId = Guid.NewGuid();
                _modNamesByStepId[stepId] = mod.Draft.Name.Trim();
                stepIds.Add(stepId);
                steps.Add(operation.AddStep(stepId));
            }

            for (int index = 0; index < mods.Count; index++)
            {
                ProgressStep step = steps[index];
                ReviewedMod mod = mods[index];
                step.Start();
                ModUploadResult result = await UploadModAsync(api, mod);
                step.Finish();
                results.Add(result);
            }
        }
        finally
        {
            foreach (Guid stepId in stepIds)
                _modNamesByStepId.TryRemove(stepId, out _);

            // The mods committed so far are in the library, whatever happened after them; the failed ones are kept to
            // check again.
            _eventBus.Publish(new ModsUploaded(results));
            await _failedUploadService.KeepAsync(mods, results);
        }

        return results;
    }

    /// <summary>
    /// The name of the mod whose upload is the progress step with this id, while it is being uploaded; null otherwise.
    /// </summary>
    public string? FindModName(Guid stepId) =>
        _modNamesByStepId.GetValueOrDefault(stepId);

    /// <summary>
    /// Whether a mod with this name (letter case ignored) is part of an upload that runs now, from its start to its end:
    /// a draft with that name is then that upload's, not an unfinished upload left behind, also while the mod server
    /// is still starting it.
    /// </summary>
    public bool IsUploading(string modName) =>
        _modNamesByStepId.Values.Any(name => string.Equals(name, modName.Trim(), StringComparison.OrdinalIgnoreCase));

    // Nothing cancels an upload: a TaskCanceledException from the client means the mod server did not answer in time.
    private async Task<ModUploadResult> UploadModAsync(DiscoveredApi api, ReviewedMod mod)
    {
        mod.TrimDraft();

        Guid modId;
        try
        {
            modId = await _modDraftClient.StartAsync(api, mod.Draft, CancellationToken.None);
        }
        catch (ModDraftRefusedException exception) when (exception.Refusal == ModDraftRefusal.Conflict)
        {
            return new ModUploadResult(mod, ModUploadOutcome.NameTaken, null);
        }
        catch (Exception exception) when (IsServerFailure(exception))
        {
            return new ModUploadResult(mod, ModUploadOutcome.Failed, null);
        }

        try
        {
            await SendFilesAsync(api, modId, mod);
            await _modDraftClient.CommitAsync(api, modId, CancellationToken.None);
            return new ModUploadResult(mod, ModUploadOutcome.Uploaded, null);
        }
        // A path that cannot be opened at all (ArgumentException, NotSupportedException) counts as a file not read too.
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException or ArgumentException or NotSupportedException)
        {
            return new ModUploadResult(mod, ModUploadOutcome.FileUnreadable, await CancelDraftAsync(api, modId));
        }
        catch (Exception exception) when (IsServerFailure(exception))
        {
            return new ModUploadResult(mod, ModUploadOutcome.Failed, await CancelDraftAsync(api, modId));
        }
    }

    private async Task SendFilesAsync(DiscoveredApi api, Guid modId, ReviewedMod mod)
    {
        foreach (ProposedFile file in mod.Files)
        {
            await using FileStream content = File.OpenRead(file.SourcePath);
            await _modDraftClient.UploadFileAsync(api, modId, file.TargetPath!, content, CancellationToken.None);
        }

        string? previewPath = mod.ProposedMod.PreviewImagePath;
        if (previewPath is null)
            return;

        await using FileStream preview = File.OpenRead(previewPath);
        await _modDraftClient.UploadPreviewAsync(api, modId, preview, CancellationToken.None);
    }

    // What arrived goes; when the mod server cannot be told, the draft stays as an unfinished upload, to be dropped later.
    // Returns the id of the draft left behind, or null.
    private async Task<Guid?> CancelDraftAsync(DiscoveredApi api, Guid modId)
    {
        try
        {
            await _modDraftClient.CancelAsync(api, modId, CancellationToken.None);
            return null;
        }
        catch (ModDraftRefusedException exception) when (exception.Refusal == ModDraftRefusal.NotFound)
        {
            return null;
        }
        catch (Exception exception) when (IsServerFailure(exception))
        {
            return modId;
        }
    }

    private static bool IsServerFailure(Exception exception) =>
        exception is ModDraftRefusedException or HttpRequestException or TaskCanceledException or JsonException;
}
