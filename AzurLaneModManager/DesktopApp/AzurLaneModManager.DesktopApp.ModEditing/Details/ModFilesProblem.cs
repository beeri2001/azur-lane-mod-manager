namespace AzurLaneModManager.DesktopApp.ModEditing.Details;

/// <summary>
/// What keeps an edited mod's files from being saved (<see cref="EditedModDetails.FindFileProblems"/>).
/// </summary>
public enum ModFilesProblem
{
    #region The files

    /// <summary>
    /// Every file was removed: a mod needs at least one.
    /// </summary>
    FilesMissing = 10,

    /// <summary>
    /// An added file is not a usable game file (<see cref="EditedModFile.Problem"/>): it has to be removed.
    /// </summary>
    UnusableFiles = 12

    #endregion
}
