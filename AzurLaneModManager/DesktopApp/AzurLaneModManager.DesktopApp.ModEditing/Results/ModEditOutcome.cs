namespace AzurLaneModManager.DesktopApp.ModEditing.Results;

/// <summary>
/// How saving an edit of a mod ended (<see cref="ModEditService"/>).
/// </summary>
public enum ModEditOutcome
{
    #region Saved

    Saved = 10,

    #endregion

    #region Refused by the mod server

    /// <summary>
    /// The mod server refused the edit: another mod or an unfinished upload has the name, or the mod is being edited elsewhere.
    /// </summary>
    Refused = 20,

    /// <summary>
    /// The mod is no longer in the mod server's library: it was deleted.
    /// </summary>
    ModGone = 21,

    /// <summary>
    /// The mod would change the same game files as other mods in a group that does not allow that (<see cref="ModEditResult.GroupOverlaps"/>); it can be saved once the
    ///  user agrees that those leave the group.
    /// </summary>
    OverlapsInGroup = 22,

    #endregion

    #region Failed

    /// <summary>
    /// The mod server could not be reached, did not answer in time, or failed otherwise.
    /// </summary>
    Failed = 30,

    /// <summary>
    /// A file or the preview to send could not be read on this PC: moved, deleted or in use.
    /// </summary>
    FileUnreadable = 31,

    /// <summary>
    /// Saving as a new mod created the copy, but editing it did not get through, and the copy could not be deleted again: the library holds a copy with only the new name.
    /// </summary>
    CopyLeft = 32

    #endregion
}
