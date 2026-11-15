namespace AzurLaneModManager.Mods.Install;

/// <summary>
/// What the phone has actually done with a mod's files (as opposed to what should be done).
/// Stored as a number in the phone's catalog database, so the existing values never change; they predate the gaps between groups, so a new member gets 10 or above
///  in the first group and 20 or above in the second.
/// </summary>
public enum ModInstallStatus
{
    #region Settled

    /// <summary>None of the mod's files are installed.</summary>
    NotInstalled = 0,

    /// <summary>All of the mod's files are installed.</summary>
    Installed = 1,

    /// <summary>Only some of the mod's files were written, for example because the disk filled up.</summary>
    BrokenInstall = 2,

    /// <summary>The mod was installed, but one of its files in the game has since been replaced or removed: by a game update, by hand or by another tool.</summary>
    NoLongerApplied = 3,

    #endregion

    #region In progress

    /// <summary>The phone is writing the mod's files right now.</summary>
    Installing = 4,

    /// <summary>The phone is deleting the mod's files right now.</summary>
    Uninstalling = 5

    #endregion
}
