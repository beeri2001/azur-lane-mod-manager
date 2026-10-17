namespace AzurLaneModManager.DesktopApp.ApiIntegration;

/// <summary>
/// Why the mod server refused a step of a draft (<see cref="ModDraftClient"/>).
/// </summary>
public enum ModDraftRefusal
{
    #region What was sent

    /// <summary>
    /// What was sent is not valid: a mod without a name, a category or files, a file the draft did not announce, a game
    /// path that is not valid, or a preview the draft did not announce.
    /// </summary>
    Invalid = 10,

    #endregion

    #region The draft or the catalog

    /// <summary>
    /// There is no such draft: it was committed or cancelled.
    /// </summary>
    NotFound = 20,

    /// <summary>
    /// The step clashes with the catalog or with the draft. Starting: a mod with that name exists or is being drafted.
    /// Sending a file or the preview: the draft is being committed. Committing: a file or the preview has not arrived, a
    /// mod with that name was added in the meantime, or the draft is busy. Cancelling: the draft is busy, or what it
    /// received could not be deleted.
    /// </summary>
    Conflict = 21

    #endregion
}
