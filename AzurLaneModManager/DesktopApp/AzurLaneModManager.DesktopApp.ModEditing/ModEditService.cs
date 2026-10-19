using System.Text.Json;
using AzurLaneModManager.ApiContract.Discovery;
using AzurLaneModManager.DesktopApp.ApiIntegration;
using AzurLaneModManager.Events;
using AzurLaneModManager.Mods;

namespace AzurLaneModManager.DesktopApp.ModEditing;

/// <summary>
/// Saves edits of mods on the mod server (<see cref="ModEditClient"/>), and publishes <see cref="ModEdited"/> when one is
/// saved. An edit that did not get through is cancelled, so the mod stays as it was; one the mod server could not be told
/// to cancel would make it refuse the next edit of the mod, so it is cancelled before that edit starts.
/// </summary>
public sealed class ModEditService
{
    private readonly ModEditClient _modEditClient;
    private readonly IEventBus _eventBus;
    private readonly Lock _lock = new Lock();
    // The mods whose edit this app started and could not cancel: the mod server keeps such an edit until it restarts.
    private readonly HashSet<Guid> _modIdsWithLeftEdit = [];

    public ModEditService(ModEditClient modEditClient, IEventBus eventBus)
    {
        _modEditClient = modEditClient;
        _eventBus = eventBus;
    }

    /// <summary>
    /// Save <paramref name="details"/> on <paramref name="api"/>: the mod gets them with a new revision, and keeps its
    /// files and preview.
    /// </summary>
    public async Task<ModEditResult> SaveDetailsAsync(DiscoveredApi api, EditedModDetails details)
    {
        // Nothing cancels a save: a TaskCanceledException from the client means the mod server did not answer in time.
        Guid modId = details.Mod.Id;
        await CancelLeftEditAsync(api, modId);

        try
        {
            await _modEditClient.StartAsync(api, modId, details.ToEditStart(), CancellationToken.None);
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
        catch (Exception exception) when (IsServerFailure(exception))
        {
            await CancelEditAsync(api, modId);
            return new ModEditResult(ModEditOutcome.Failed, null);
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
        exception is ModServerRefusedException or HttpRequestException or TaskCanceledException or JsonException;
}
