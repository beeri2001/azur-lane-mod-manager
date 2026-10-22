namespace AzurLaneModManager.DesktopApp.ModEditing;

/// <summary>
/// Why a file added to a mod cannot be one of its game files (<see cref="EditedModFile.Problem"/>); the files are not
/// saved while the mod has one (<see cref="ModFilesProblem.UnusableFiles"/>).
/// </summary>
public enum EditedModFileProblem
{
    #region Not a usable bundle

    /// <summary>
    /// The file is not a Unity bundle.
    /// </summary>
    NotBundle = 10,

    /// <summary>
    /// The file is a Unity bundle that cannot be read: cut short or changed by hand.
    /// </summary>
    Damaged = 11,

    /// <summary>
    /// The file could not be opened: in use by another program, or gone.
    /// </summary>
    Unreadable = 12

    #endregion
}
