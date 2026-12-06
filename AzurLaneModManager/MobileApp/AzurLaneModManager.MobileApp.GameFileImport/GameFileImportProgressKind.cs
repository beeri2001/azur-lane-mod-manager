namespace AzurLaneModManager.MobileApp.GameFileImport;

/// <summary>
/// What the progress of the import from Android is about: its operations in the progress service.
/// </summary>
public enum GameFileImportProgressKind
{
    #region Finding

    /// <summary>
    /// The scan of the game's files for modded files no library mod has: one step for the listing and the hash lists, then one per file it reads.
    /// </summary>
    Scan = 10,

    #endregion

    #region Sending

    /// <summary>
    /// Sending the modded files to the mod server to import, one step per file.
    /// </summary>
    Send = 20

    #endregion
}
