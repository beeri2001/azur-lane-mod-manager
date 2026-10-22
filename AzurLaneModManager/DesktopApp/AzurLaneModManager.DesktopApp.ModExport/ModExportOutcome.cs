namespace AzurLaneModManager.DesktopApp.ModExport;

/// <summary>
/// How the export of one mod ended (<see cref="ModExportResult"/>).
/// </summary>
public enum ModExportOutcome
{
    #region Exported

    /// <summary>
    /// The mod's directory holds its files, its preview and its metadata file.
    /// </summary>
    Exported = 10,

    #endregion

    #region Not exported; what it wrote is deleted

    /// <summary>
    /// The mod server could not be reached, failed, no longer has the mod, or sent a file other than its catalog says.
    /// </summary>
    Failed = 20,

    /// <summary>
    /// A file could not be written on this PC (the disk is full, or writing there is not allowed).
    /// </summary>
    WriteFailed = 21,

    #endregion
}
