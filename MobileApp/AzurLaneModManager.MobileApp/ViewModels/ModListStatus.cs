namespace AzurLaneModManager.MobileApp.ViewModels;

/// <summary>
/// The status a mod card shows, and what the state filter matches on.
/// </summary>
public enum ModListStatus
{
    NotInstalled,
    Installed,
    BrokenInstall,
    NoLongerApplied,

    /// <summary>The mod is not installed and some of its files are not on the phone (yet), so it cannot be installed.</summary>
    NotFullySynced,

    /// <summary>The phone is writing the mod's files.</summary>
    Installing,

    /// <summary>The phone is deleting the mod's files.</summary>
    Uninstalling
}
