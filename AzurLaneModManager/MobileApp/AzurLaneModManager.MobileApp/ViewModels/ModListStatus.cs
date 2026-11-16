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

    /// <summary>The mod is installed, but its files changed since (an edit on the Api): the game has the earlier version.</summary>
    InstalledOutdated = 14,

    /// <summary>The mod server no longer has the mod, but it may still be in the game: uninstalling it is all that is left, and takes it off the phone too.</summary>
    DeletedOnModServer = 15,

    #endregion

    #region Not installable yet

    /// <summary>The mod is not installed and some of its files are not on the phone (yet), so it cannot be installed.</summary>
    NotFullySynced = 20,

    #endregion

    #region In progress

    /// <summary>The phone is writing the mod's files.</summary>
    Installing = 30,

    /// <summary>The phone is deleting the mod's files.</summary>
    Uninstalling = 31,

    #endregion

    #region Not known

    /// <summary>
    /// The check of the installed mods could not reach the game's files (Shizuku is not running or has not allowed the app), so whether the game holds what the mod's
    ///  state says is not known.
    /// Every card shows it until a check succeeds.
    /// </summary>
    Unknown = 40

    #endregion
}
