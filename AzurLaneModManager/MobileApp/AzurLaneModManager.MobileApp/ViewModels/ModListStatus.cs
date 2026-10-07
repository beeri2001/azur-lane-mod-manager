namespace AzurLaneModManager.MobileApp.ViewModels;

/// <summary>
/// The status a mod card shows, and what the state filter matches on.
/// </summary>
public enum ModListStatus
{
    #region Settled

    NotInstalled = 10,
    Installed = 11,
    BrokenInstall = 12,
    NoLongerApplied = 13,

    #endregion

    #region Not installable yet

    /// <summary>The mod is not installed and some of its files are not on the phone (yet), so it cannot be installed.</summary>
    NotFullySynced = 20,

    #endregion

    #region In progress

    /// <summary>The phone is writing the mod's files.</summary>
    Installing = 30,

    /// <summary>The phone is deleting the mod's files.</summary>
    Uninstalling = 31

    #endregion
}
