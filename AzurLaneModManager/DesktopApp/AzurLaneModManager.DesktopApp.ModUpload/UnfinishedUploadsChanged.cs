using AzurLaneModManager.Events;

namespace AzurLaneModManager.DesktopApp.ModUpload;

/// <summary>
/// An unfinished upload was dropped from a mod server (<see cref="UnfinishedUploadService.TryDropAsync"/>), by the user or by the app, so the list of them is no
///  longer what it was.
/// </summary>
public sealed class UnfinishedUploadsChanged : AppEvent
{
}
