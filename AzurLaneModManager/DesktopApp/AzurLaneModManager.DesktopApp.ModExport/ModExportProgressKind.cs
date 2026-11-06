namespace AzurLaneModManager.DesktopApp.ModExport;

/// <summary>
/// What the export reports to the progress service; the app turns it into the progress window's texts.
/// </summary>
public enum ModExportProgressKind
{
    #region The whole export

    /// <summary>
    /// Exporting the selected mods, one step per mod, each carrying the mod's id.
    /// </summary>
    Export = 10

    #endregion
}
