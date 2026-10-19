namespace AzurLaneModManager.DesktopApp.ModEditing;

/// <summary>
/// What saving an edit reports to the progress service; the app turns it into the progress window's texts.
/// </summary>
public enum ModEditProgressKind
{
    #region The whole save

    /// <summary>
    /// Saving an edit that sends files or a preview: one step per file, each step with the file's game path, and one
    /// without a path for the preview.
    /// </summary>
    Save = 10

    #endregion
}
