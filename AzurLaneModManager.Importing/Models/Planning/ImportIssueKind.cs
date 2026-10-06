namespace AzurLaneModManager.Importing.Models.Planning;

/// <summary>
/// What became of a file or directory that is not part of a proposed mod.
/// </summary>
public enum ImportIssueKind
{
    #region Not part of a mod

    /// <summary>
    /// Known not to be part of a mod, and left out on purpose.
    /// </summary>
    Ignored = 10,

    /// <summary>
    /// Not something the importer knows; it may need a look.
    /// </summary>
    NotRecognized = 11,

    #endregion

    #region Meant as a mod

    /// <summary>
    /// Meant as a mod, but it breaks a rule, so it is not proposed.
    /// </summary>
    Invalid = 20

    #endregion
}
