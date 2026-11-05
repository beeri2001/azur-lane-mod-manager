namespace AzurLaneModManager.DesktopApp.ApiIntegration.Clients;

/// <summary>
/// Why the mod server refused a step of an upload or an edit, a copy or a delete (<see cref="ModDraftClient"/>,
/// <see cref="ModEditClient"/>).
/// What it means for each step is in that step's documentation.
/// </summary>
public enum ModServerRefusal
{
    #region What was sent

    /// <summary>
    /// What was sent is not valid: a mod without a name, a category or files, a file that was not announced, a game path
    /// that is not valid, or a preview that was not announced.
    /// </summary>
    Invalid = 10,

    #endregion

    #region The draft, the edit or the catalog

    /// <summary>
    /// There is no such draft, edit or mod: a draft was committed or cancelled, an edit was committed, cancelled or lost
    /// when the mod server restarted, a mod was deleted.
    /// </summary>
    NotFound = 20,

    /// <summary>
    /// The step clashes with the catalog, or with the draft or the edit: for example a mod with that name exists or is
    /// being drafted, the mod is already being edited, a file has not arrived when committing, or the draft or the edit is
    /// busy.
    /// </summary>
    Conflict = 21

    #endregion
}
