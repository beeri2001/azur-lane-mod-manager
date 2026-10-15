namespace AzurLaneModManager.MobileApp.ModInstall;

/// <summary>
/// How the check of the installed mods against the game's files (<see cref="ModInstaller.VerifyInstalledAsync"/>) went.
/// </summary>
public enum InstalledModsCheckResult
{
    #region Checked

    /// <summary>
    /// Every mod was checked, and the install states say what the game's files hold.
    /// </summary>
    Checked = 10,

    #endregion

    #region Not checked

    /// <summary>
    /// Azur Lane is not installed, so there are no game files to check against.
    /// </summary>
    GameNotInstalled = 20,

    /// <summary>
    /// The game's files could not be reached (Shizuku is not running or has not allowed the app), so the install states
    /// may not match the game's files.
    /// </summary>
    GameFilesUnreachable = 21

    #endregion
}
