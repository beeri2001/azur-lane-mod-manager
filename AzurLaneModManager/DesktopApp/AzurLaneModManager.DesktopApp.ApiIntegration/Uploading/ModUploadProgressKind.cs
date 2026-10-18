namespace AzurLaneModManager.DesktopApp.ApiIntegration.Uploading;

/// <summary>
/// What the upload reports to the progress service; the app turns it into the progress window's texts.
/// </summary>
public enum ModUploadProgressKind
{
    #region The whole upload

    /// <summary>
    /// Uploading the mods of a review, one step per mod.
    /// </summary>
    Upload = 10

    #endregion
}
