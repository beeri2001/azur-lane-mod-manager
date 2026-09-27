using AzurLaneModManager.Core.Events;
using AzurLaneModManager.MobileApp.Services;

namespace AzurLaneModManager.MobileApp.Events;

/// <summary>
/// The sync with the Api changed state or reports new progress. A sync that ended (<see cref="ModSyncState.Synced"/> or
/// <see cref="ModSyncState.Failed"/>) may have changed the local catalog; see <see cref="ModCatalogChanged"/> for that.
/// </summary>
public sealed class SyncStateChanged : AppEvent
{
    public ModSyncState State { get; }

    /// <summary>
    /// A short description of the state, for example "Synced 138 mods".
    /// </summary>
    public string Message { get; }

    public SyncStateChanged(ModSyncState state, string message)
    {
        State = state;
        Message = message;
    }
}
