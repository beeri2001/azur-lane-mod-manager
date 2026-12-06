namespace AzurLaneModManager.MobileApp.GameFileImport;

/// <summary>
/// What <see cref="GameFileImportService"/> is doing right now.
/// </summary>
public enum GameFileImportActivity
{
    #region Idle

    /// <summary>Nothing is running.</summary>
    None = 10,

    #endregion

    #region Busy

    /// <summary>The game's files are being scanned.</summary>
    Scanning = 20,

    /// <summary>The modded files are being sent to the mod server.</summary>
    Sending = 21,

    /// <summary>The list of files sent before is being cleared, so they are offered again.</summary>
    ForgettingSent = 22

    #endregion
}
