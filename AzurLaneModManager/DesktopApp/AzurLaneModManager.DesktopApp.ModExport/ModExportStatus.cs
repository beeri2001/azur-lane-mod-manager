namespace AzurLaneModManager.DesktopApp.ModExport;

/// <summary>
/// Whether an export ran (<see cref="ModExportSummary"/>): an export that did not leaves nothing written.
/// </summary>
public enum ModExportStatus
{
    #region Ran

    /// <summary>
    /// The export ran; each mod's own result says how it ended.
    /// </summary>
    Done = 10,

    #endregion

    #region Did not run

    /// <summary>
    /// The export's directory exists already, or something took its name while the export ran; nothing is overwritten.
    /// </summary>
    DirectoryExists = 20,

    /// <summary>
    /// Nothing could be written where the export goes (the place does not exist, or writing there is not allowed).
    /// </summary>
    DirectoryUnwritable = 21,

    #endregion
}
