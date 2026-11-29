namespace AzurLaneModManager.MobileApp.Updating;

/// <summary>
/// How <see cref="MobileUpdateService.PrepareAsync"/> ended.
/// </summary>
public enum MobileUpdatePreparationOutcome
{
    #region Ready

    /// <summary>
    /// The APK is downloaded and checked, and can be installed.
    /// </summary>
    Ready = 10,

    #endregion

    #region The update cannot go on right now

    /// <summary>
    /// The mod server knows no release newer than this app.
    /// </summary>
    NoNewerRelease = 20,

    /// <summary>
    /// The mod server does not offer an APK for the latest release.
    /// </summary>
    ApkNotOffered = 21,

    /// <summary>
    /// The mod server is still downloading the APK.
    /// </summary>
    ApkNotReady = 22,

    /// <summary>
    /// Another preparation is running.
    /// </summary>
    AlreadyPreparing = 23,

    /// <summary>
    /// The APK was signed with another key than this app, so it cannot install over it.
    /// </summary>
    SignedWithAnotherKey = 24,

    #endregion

    #region Failures

    /// <summary>
    /// The mod server could not be reached, stopped sending, or failed otherwise.
    /// </summary>
    ModServerFailed = 30,

    /// <summary>
    /// What arrived is not the file the mod server listed.
    /// </summary>
    ApkNotTheListedFile = 31,

    /// <summary>
    /// The APK could not be written on this device.
    /// </summary>
    CouldNotWrite = 32

    #endregion
}
