namespace AzurLaneModManager.Core.Mods;

/// <summary>
/// What state a mod's installation is really in. This is entirely the phone's own: the Api and the desktop app have no
/// say over which mods are installed, and never read or change it.
/// </summary>
public class ModInstallState
{
    public Guid ModId { get; set; }

    /// <summary>
    /// What the phone has confirmed is really there. Only the phone changes this.
    /// </summary>
    public ModInstallStatus Status { get; set; }
}
