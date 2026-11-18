namespace AzurLaneModManager.MobileApp.Updating;

/// <summary>
/// How <see cref="ApkDownloader.DownloadAsync"/> ended.
/// </summary>
public enum ApkDownloadResult
{
    #region Downloaded

    /// <summary>
    /// The file holds the listed APK.
    /// </summary>
    Downloaded = 10,

    #endregion

    #region Not downloaded

    /// <summary>
    /// What arrived is not the listed APK, and the file was deleted.
    /// </summary>
    NotTheListedFile = 20,

    /// <summary>
    /// The mod server has no APK for its latest release.
    /// </summary>
    NotOffered = 21,

    /// <summary>
    /// The mod server is still downloading the APK.
    /// </summary>
    NotReady = 22,

    /// <summary>
    /// The mod server could not be reached or stopped sending; what arrived stays in the file for the next try.
    /// </summary>
    ModServerFailed = 23

    #endregion
}
