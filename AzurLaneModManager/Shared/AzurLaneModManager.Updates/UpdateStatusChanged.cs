using AzurLaneModManager.Events;

namespace AzurLaneModManager.Updates;

/// <summary>
/// The app's update check found something new (<see cref="UpdateCheckService.Status"/>), or started.
/// </summary>
public sealed class UpdateStatusChanged : AppEvent
{
    public UpdateStatus Status { get; }

    public UpdateStatusChanged(UpdateStatus status)
    {
        Status = status;
    }
}
