namespace AzurLaneModManager.Bundles.Identity;

/// <summary>
/// What <see cref="UnityBundleSignatureChecker.Check"/> found for a file.
/// </summary>
public enum UnityBundleCheck
{
    #region Read

    /// <summary>
    /// The file starts with a Unity bundle's signature.
    /// </summary>
    Bundle = 10,

    /// <summary>
    /// The file is something else: an image or a note, for example.
    /// </summary>
    NotBundle = 11,

    #endregion

    #region Not read

    /// <summary>
    /// The file could not be opened.
    /// </summary>
    Unreadable = 20

    #endregion
}
