namespace AzurLaneModManager.DesktopApp.ModEditing;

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
    /// A file the mod gains has no game directory yet.
    /// </summary>
    GameDirectoryMissing = 11

    #endregion
}
