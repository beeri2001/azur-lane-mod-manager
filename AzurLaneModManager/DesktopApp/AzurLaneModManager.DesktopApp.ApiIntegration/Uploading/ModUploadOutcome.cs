namespace AzurLaneModManager.DesktopApp.ApiIntegration.Uploading;

/// <summary>
/// How the upload of one mod ended (<see cref="ModUploadResult"/>).
/// </summary>
public enum ModUploadOutcome
{
    #region Uploaded

    /// <summary>
    /// The mod is in the mod server's library.
    /// </summary>
    Uploaded = 10,

    #endregion

    #region Not uploaded

    /// <summary>
    /// The mod server already has a mod, or an unfinished upload, with this name.
    /// </summary>
    NameTaken = 20,

    /// <summary>
    /// One of the mod's files, or its preview, could not be read on this PC.
    /// </summary>
    FileUnreadable = 21,

    /// <summary>
    /// The mod server could not be reached, did not answer in time, or refused the mod for another reason.
    /// </summary>
    Failed = 22

    #endregion
}
