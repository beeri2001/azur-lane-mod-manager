using AzurLaneModManager.Events;

namespace AzurLaneModManager.DesktopApp.Storage;

/// <summary>
/// The mod server's storage (<see cref="ModServerStorage"/>) was read again, could not be read, or is no longer known because the mod server was lost.
/// </summary>
public sealed class ModServerStorageChanged : AppEvent
{
}
