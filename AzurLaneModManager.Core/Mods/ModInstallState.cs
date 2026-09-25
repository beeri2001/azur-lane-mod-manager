namespace AzurLaneModManager.Core.Mods;

/// <summary>
/// Whether a mod should be installed, and what state its installation is really in.
/// </summary>
public class ModInstallState
{
    public Guid ModId { get; set; }

    /// <summary>
    /// What should be applied on the phone. Can be set from any app.
    /// </summary>
    public bool DesiredInstalled { get; set; }

    /// <summary>
    /// What the phone has confirmed is really there. Only the phone changes this.
    /// </summary>
    public ModInstallStatus Status { get; set; }

    /// <summary>
    /// Whether the phone still has to act: the mod should be installed but is not, or should not be but is.
    /// </summary>
    public bool IsPending => DesiredInstalled != (Status == ModInstallStatus.Installed);
}
