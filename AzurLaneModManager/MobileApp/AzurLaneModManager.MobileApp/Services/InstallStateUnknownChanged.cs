using AzurLaneModManager.Events;

namespace AzurLaneModManager.MobileApp.Services;

/// <summary>
/// Whether the installed mods' state is known changed: it is not while the game's files cannot be reached (see <see cref="InstalledModsCheckService"/>).
/// </summary>
public sealed class InstallStateUnknownChanged : AppEvent
{
    public bool IsInstallStateUnknown { get; }

    public InstallStateUnknownChanged(bool isInstallStateUnknown)
    {
        IsInstallStateUnknown = isInstallStateUnknown;
    }
}
