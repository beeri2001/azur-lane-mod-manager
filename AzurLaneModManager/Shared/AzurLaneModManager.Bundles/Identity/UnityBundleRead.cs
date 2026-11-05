namespace AzurLaneModManager.Bundles.Identity;

/// <summary>
/// How <see cref="UnityBundleIdentityReader.Read"/> went for a file.
/// </summary>
public enum UnityBundleRead
{
    #region Read

    /// <summary>
    /// The bundle was read; <see cref="UnityBundleReading.Identity"/> says what it is.
    /// </summary>
    Read = 10,

    #endregion

    #region Not read

    /// <summary>
    /// The file is not a Unity bundle (see <see cref="UnityBundleCheck.NotBundle"/>).
    /// </summary>
    NotBundle = 20,

    /// <summary>
    /// The file could not be opened.
    /// </summary>
    Unreadable = 21,

    /// <summary>
    /// The file starts as a bundle, but what follows could not be read: cut short, changed by hand, or a kind of bundle
    /// that does not name itself.
    /// </summary>
    Damaged = 22

    #endregion
}
