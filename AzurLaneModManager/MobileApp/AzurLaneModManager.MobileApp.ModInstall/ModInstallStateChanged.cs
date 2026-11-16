using AzurLaneModManager.Events;

namespace AzurLaneModManager.MobileApp.ModInstall;

/// <summary>
/// The install state of a mod was stored again (it is installed, removed, no longer applied, ...), so what a list shows about it is out of date.
/// Also published when a mod the mod server no longer has is uninstalled and with that leaves the phone's catalog.
/// </summary>
public sealed class ModInstallStateChanged : AppEvent
{
    public Guid ModId { get; }

    public ModInstallStateChanged(Guid modId)
    {
        ModId = modId;
    }
}
