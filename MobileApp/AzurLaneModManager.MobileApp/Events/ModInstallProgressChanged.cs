using AzurLaneModManager.Core.Events;
using AzurLaneModManager.MobileApp.Services;

namespace AzurLaneModManager.MobileApp.Events;

/// <summary>
/// What <see cref="ModInstaller"/> is doing to a mod changed. Carries only the fact, not a message or a display decision -
/// those are for whoever is watching to decide.
/// </summary>
public sealed class ModInstallProgressChanged : AppEvent
{
    public Guid ModId { get; }

    public ModInstallActivity Activity { get; }

    public ModInstallProgressChanged(Guid modId, ModInstallActivity activity)
    {
        ModId = modId;
        Activity = activity;
    }
}
