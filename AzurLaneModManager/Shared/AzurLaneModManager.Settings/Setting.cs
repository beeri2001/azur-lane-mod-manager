namespace AzurLaneModManager.Settings;

/// <summary>
/// Everything the apps remember on the device between runs.
/// A setting is on the device only: it is not in the mod catalog and is not synced with the Api.
/// </summary>
public enum Setting
{
    #region How the app looks

    /// <summary>
    /// The theme the user chose.
    /// </summary>
    Theme = 10,

    /// <summary>
    /// The size the user chose for the mod cards.
    /// </summary>
    ModCardSize = 11,

    /// <summary>
    /// The size and position the desktop app's window had last time, and whether it was maximised.
    /// </summary>
    WindowPlacement = 12,

    #endregion

    #region The mod server

    /// <summary>
    /// The address of the mod server the user typed in.
    /// </summary>
    ApiAddress = 20,

    /// <summary>
    /// Below how many gigabytes free the desktop app calls the mod server's disk almost full.
    /// </summary>
    DiskAlmostFullGigabytes = 21,

    #endregion

    #region Exporting

    /// <summary>
    /// The directory the last export was saved to.
    /// </summary>
    ExportDirectory = 30,

    #endregion

    #region Updating

    /// <summary>
    /// The commit of the release the app started updating to, until its next start has compared itself with it.
    /// </summary>
    UpdatingToCommit = 40,

    #endregion

    #region The game's files

    /// <summary>
    /// Set once a scan of the game's files for modded files no library mod has ran to its end, so the scan at the app's first start does not run again.
    /// </summary>
    GameFilesScanned = 50,

    #endregion

    #region Syncing

    /// <summary>
    /// When the Android app's last sync with the mod server ran to its end.
    /// </summary>
    LastSyncTime = 60

    #endregion
}
