namespace AzurLaneModManager.MobileApp.GameFileImport;

/// <summary>
/// How a scan of the game's files went (<see cref="GameFileScanner"/>).
/// </summary>
public enum GameFileScanOutcome
{
    #region Scanned

    /// <summary>
    /// The whole game was compared with its hash lists.
    /// </summary>
    Scanned = 10,

    #endregion

    #region Not scanned

    /// <summary>
    /// Azur Lane is not installed.
    /// </summary>
    GameNotInstalled = 20,

    /// <summary>
    /// The game's files could not be reached (Shizuku is not running or has not allowed the app).
    /// </summary>
    GameFilesUnreachable = 21,

    /// <summary>
    /// The game has no hash lists, or no AssetBundles directory: it was never started.
    /// </summary>
    GameNeverStarted = 22,

    /// <summary>
    /// The game's files could be reached, but reading them failed.
    /// </summary>
    ReadFailed = 23

    #endregion
}
