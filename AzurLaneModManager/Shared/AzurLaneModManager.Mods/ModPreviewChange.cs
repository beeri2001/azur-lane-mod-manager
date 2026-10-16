namespace AzurLaneModManager.Mods;

/// <summary>
/// What an edit of a mod does with its preview image.
/// </summary>
public enum ModPreviewChange
{
    #region Unchanged

    Keep = 10,

    #endregion

    #region Changed

    /// <summary>
    /// A new image is uploaded for the edit and replaces the preview (or becomes the first one).
    /// </summary>
    Replace = 20,

    /// <summary>
    /// The mod no longer has a preview.
    /// </summary>
    Remove = 21,

    #endregion
}
