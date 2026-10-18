using AzurLaneModManager.Events;

namespace AzurLaneModManager.DesktopApp.ApiIntegration.Uploading;

/// <summary>
/// The failed uploads kept on this PC changed (<see cref="FailedUploadService.GetFailedUploadsAsync"/>): an upload ended or
/// started, or one was forgotten.
/// </summary>
public sealed class FailedUploadsChanged : AppEvent
{
}
