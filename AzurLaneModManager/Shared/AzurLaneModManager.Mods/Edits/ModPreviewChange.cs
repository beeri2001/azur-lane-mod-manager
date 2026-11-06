namespace AzurLaneModManager.Mods.Edits;

/// <summary>
/// What an edit of a mod does with one of its images: its preview, or its card image.
/// </summary>
public enum ModPreviewChange
{
    #region Unchanged

    Keep = 10,

    #endregion

    #region Changed

    /// <summary>
    /// A new image is uploaded for the edit and replaces the old one (or becomes the first one).
    /// </summary>
    Replace = 20,

    /// <summary>
    /// The mod no longer has the image.
    /// </summary>
    Remove = 21,

    #endregion
}
