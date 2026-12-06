using AzurLaneModManager.Events;

namespace AzurLaneModManager.DesktopApp;

/// <summary>
/// The app's window became the active window: it opened, or the user came back to it from another program.
/// </summary>
public sealed class AppWindowActivated : AppEvent
{
}
