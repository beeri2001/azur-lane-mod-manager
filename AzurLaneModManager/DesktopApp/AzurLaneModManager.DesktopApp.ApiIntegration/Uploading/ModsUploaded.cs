using AzurLaneModManager.DesktopApp.Uploads;
using AzurLaneModManager.Events;

namespace AzurLaneModManager.DesktopApp.ApiIntegration.Uploading;

/// <summary>
/// An upload of reviewed mods ended (<see cref="ModUploadService"/>): how each mod's upload ended, in the order they were
/// given.
/// </summary>
public sealed class ModsUploaded : AppEvent
{
    public IReadOnlyList<ModUploadResult> Results { get; }

    public ModsUploaded(IReadOnlyList<ModUploadResult> results)
    {
        Results = results;
    }
}
