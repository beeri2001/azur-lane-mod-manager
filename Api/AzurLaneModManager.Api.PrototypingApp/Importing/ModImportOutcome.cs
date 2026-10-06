namespace AzurLaneModManager.Api.PrototypingApp.Importing;

/// <summary>
/// What the import did with one proposed mod.
/// </summary>
public enum ModImportOutcome
{
    #region Imported

    /// <summary>
    /// Its files are in the library storage and the mod is in the catalog.
    /// </summary>
    Imported = 10,

    #endregion

    #region Left out

    /// <summary>
    /// The catalog already has a mod with this name.
    /// </summary>
    AlreadyInCatalog = 20,

    /// <summary>
    /// The planner marked it for a manual review, which the import command cannot do.
    /// </summary>
    NeedsReview = 21,

    /// <summary>
    /// Copying a file or saving the mod failed; nothing of it was kept.
    /// </summary>
    Failed = 22

    #endregion
}
