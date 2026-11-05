namespace AzurLaneModManager.DesktopApp.ModEditing.Results;

/// <summary>
/// What saving an edit, or changing several mods at once, reports to the progress service; the app turns it into the
/// progress window's texts.
/// </summary>
public enum ModEditProgressKind
{
    #region The whole save

    /// <summary>
    /// Saving an edit that sends files or a preview: one step per file, each step with the file's game path, and one
    /// without a path for the preview.
    /// </summary>
    Save = 10,

    #endregion

    #region Several mods

    /// <summary>
    /// Adding a tag to several mods: one step per mod, with its id.
    /// </summary>
    AddTag = 20,

    /// <summary>
    /// Deleting several mods: one step per mod, with its id.
    /// </summary>
    Delete = 21

    #endregion
}
