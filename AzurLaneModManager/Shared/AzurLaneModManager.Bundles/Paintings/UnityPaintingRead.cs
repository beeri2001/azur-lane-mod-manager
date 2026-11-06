namespace AzurLaneModManager.Bundles.Paintings;

/// <summary>
/// How <see cref="UnityPaintingReader"/> went for a file.
/// </summary>
public enum UnityPaintingRead
{
    #region Read

    /// <summary>
    /// The painting was read; <see cref="UnityPaintingReading.Painting"/> holds it.
    /// </summary>
    Read = 10,

    #endregion

    #region The file

    /// <summary>
    /// The file is not a Unity bundle.
    /// </summary>
    NotBundle = 20,

    /// <summary>
    /// The file, or one of the layers' bundles, could not be opened.
    /// </summary>
    Unreadable = 21,

    /// <summary>
    /// The file, or one of the layers' bundles, starts as a bundle but cannot be read as one, or holds something the reader does not know (a texture format it cannot
    ///  decode, a mesh it cannot read).
    /// </summary>
    Damaged = 22,

    #endregion

    #region The painting

    /// <summary>
    /// The bundle holds no painting: no prefab with a picture (for a layer's bundle read alone, no sprite).
    /// </summary>
    NotPainting = 30,

    /// <summary>
    /// The painting names a layer bundle that is not among the files it was given.
    /// </summary>
    LayerMissing = 31

    #endregion
}
