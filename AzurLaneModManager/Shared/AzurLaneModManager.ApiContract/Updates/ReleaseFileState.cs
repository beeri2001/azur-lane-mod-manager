namespace AzurLaneModManager.ApiContract.Updates;

/// <summary>
/// Whether the Api has a file of the latest release ready to give the apps.
/// Part of what stays the same in every version: an older app cannot read a value added later, so no value is ever added.
/// </summary>
public enum ReleaseFileState
{
    #region Not ready

    /// <summary>
    /// The Api has not downloaded the file yet; asking for it starts the download.
    /// </summary>
    NotDownloaded = 10,

    /// <summary>
    /// The Api is downloading the file from GitHub.
    /// </summary>
    Downloading = 11,

    /// <summary>
    /// The Api's last download of the file failed (GitHub could not be reached, the file was not the one the release lists, or there was no room for it); asking for it
    ///  tries again.
    /// </summary>
    DownloadFailed = 12,

    #endregion

    #region Ready

    /// <summary>
    /// The Api has the file, checked against its digest, and gives it on request.
    /// </summary>
    Ready = 20

    #endregion
}
