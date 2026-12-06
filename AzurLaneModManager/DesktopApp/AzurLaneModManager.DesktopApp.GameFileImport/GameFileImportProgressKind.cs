namespace AzurLaneModManager.DesktopApp.GameFileImport;

/// <summary>
/// What the progress of the import from Android is about on the desktop: its operations in the progress service.
/// </summary>
public enum GameFileImportProgressKind
{
    #region Downloading

    /// <summary>
    /// Downloading the game files the phone sent, one step per file.
    /// </summary>
    Download = 10

    #endregion
}
