namespace AzurLaneModManager.MobileApp.ViewModels;

/// <summary>
/// The status a mod card shows, and what the state filter matches on.
/// </summary>
public enum ModListStatus
{
    NotInstalled,
    Installed,

    /// <summary>The phone still has to install or remove the mod.</summary>
    Pending,

    BrokenInstall,
    NoLongerApplied
}
