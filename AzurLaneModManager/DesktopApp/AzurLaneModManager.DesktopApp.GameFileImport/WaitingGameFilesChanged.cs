using AzurLaneModManager.Events;

namespace AzurLaneModManager.DesktopApp.GameFileImport;

/// <summary>
/// What is known about the game files waiting on the mod server changed (<see cref="GameFileImportService.WaitingFiles"/>).
/// </summary>
public sealed class WaitingGameFilesChanged : AppEvent
{
}
