using AzurLaneModManager.Events;

namespace AzurLaneModManager.MobileApp.GameFileImport;

/// <summary>
/// The import from Android changed: a scan or a send started or ended, so <see cref="GameFileImportService"/>'s activity, last scan or last send is new.
/// </summary>
public sealed class GameFileImportChanged : AppEvent
{
}
