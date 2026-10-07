using AzurLaneModManager.Core.Events;
using AzurLaneModManager.Events;

namespace AzurLaneModManager.MobileApp.ModSync;

/// <summary>
/// The sync with the Api changed state or reports new progress. A sync that ended (<see cref="ModSyncState.Synced"/> or
/// <see cref="ModSyncState.Failed"/>) may have changed the local catalog; see <see cref="ModCatalogChanged"/> for that.
/// </summary>
public sealed class SyncStateChanged : AppEvent
{
    public ModSyncStatus Status { get; }

    public SyncStateChanged(ModSyncStatus status)
    {
        Status = status;
    }
}
