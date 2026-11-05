namespace AzurLaneModManager.DesktopApp.ModEditing.Results;

/// <summary>
/// How a change to several mods at once ended (<see cref="ModEditService.AddTagAsync"/>,
/// <see cref="ModEditService.DeleteAsync(AzurLaneModManager.ApiContract.Discovery.DiscoveredApi, IReadOnlyList{Guid})"/>):
/// how many mods have the change, and how many could not be changed (refused, or the mod server not reachable).
/// </summary>
public sealed class ModBatchResult
{
    public int DoneCount { get; }

    public int FailedCount { get; }

    public ModBatchResult(int doneCount, int failedCount)
    {
        DoneCount = doneCount;
        FailedCount = failedCount;
    }
}
