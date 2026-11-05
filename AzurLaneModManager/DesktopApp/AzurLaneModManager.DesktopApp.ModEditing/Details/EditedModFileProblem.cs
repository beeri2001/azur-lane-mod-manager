namespace AzurLaneModManager.DesktopApp.ModEditing.Details;

/// <summary>
/// Why a file added to a mod cannot be one of its game files (<see cref="EditedModFile.Problem"/>); the files are not
/// saved while the mod has one (<see cref="ModFilesProblem.UnusableFiles"/>). Either the file is no usable bundle, or it
/// is not of the mod's type.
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
    Unreadable = 12,

    #endregion

    #region Not a file of the mod's type

    /// <summary>
    /// The file is a game file of another type than the mod's (a login screen's in a skin, for example): a mod holds one
    /// type.
    /// </summary>
    OtherKind = 20,

    /// <summary>
    /// The file is a game file no type of mod claims: the manager does not support that kind of mod yet.
    /// </summary>
    UnsupportedKind = 21

    #endregion
}
