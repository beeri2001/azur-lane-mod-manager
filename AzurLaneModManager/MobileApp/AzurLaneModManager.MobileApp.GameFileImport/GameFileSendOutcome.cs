namespace AzurLaneModManager.MobileApp.GameFileImport;

/// <summary>
/// How sending the modded files to the mod server went (<see cref="GameFileSender"/>).
/// </summary>
public enum GameFileSendOutcome
{
    #region Ran to its end

    /// <summary>
    /// Every file was tried; <see cref="GameFileSendResult.FailedCount"/> says how many did not arrive.
    /// </summary>
    Sent = 10,

    #endregion

    #region Stopped

    /// <summary>
    /// No mod server was found to send to.
    /// </summary>
    NoModServer = 20,

    /// <summary>
    /// The files do not fit on the mod server's disk; nothing was sent.
    /// </summary>
    NoRoom = 21,

    /// <summary>
    /// The mod server could not be reached, before the first file or partway.
    /// </summary>
    ModServerUnreachable = 22,

    /// <summary>
    /// The game's files could not be reached (Shizuku is not running or has not allowed the app), partway.
    /// </summary>
    GameFilesUnreachable = 23

    #endregion
}
