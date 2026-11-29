namespace AzurLaneModManager.DesktopApp.ApiIntegration.Updating;

/// <summary>
/// How preparing the desktop app's update ended (<see cref="DesktopUpdateService.PrepareAsync"/>).
/// </summary>
public enum DesktopUpdatePreparationOutcome
{
    #region Prepared

    /// <summary>
    /// The new version is unpacked, and its launcher can be started.
    /// </summary>
    Ready = 10,

    #endregion

    #region Nothing to update from

    /// <summary>
    /// This program does not run from a release, so it has no launcher to update it.
    /// </summary>
    NotInRelease = 20,

    /// <summary>
    /// The mod server knows no release newer than this build.
    /// </summary>
    NoNewerRelease = 21,

    /// <summary>
    /// The latest release has no zip for this program.
    /// </summary>
    ZipNotOffered = 22,

    /// <summary>
    /// The mod server has not downloaded the zip yet; asking for it made the mod server start, so a later try can work.
    /// </summary>
    ZipNotReady = 23,

    /// <summary>
    /// Another preparation is still running.
    /// </summary>
    AlreadyPreparing = 24,

    #endregion

    #region Failed

    /// <summary>
    /// The disk has too little room for the zip and its unpacked files.
    /// </summary>
    NoRoom = 30,

    /// <summary>
    /// The mod server could not be reached, failed, or stopped sending.
    /// </summary>
    ModServerFailed = 31,

    /// <summary>
    /// What the mod server sent is not the file it listed: its size or its digest differs.
    /// </summary>
    ZipNotTheListedFile = 32,

    /// <summary>
    /// The zip does not hold a usable desktop app.
    /// </summary>
    ZipRefused = 33,

    /// <summary>
    /// A swap of an earlier update was cut off, and its launcher has not finished or undone it yet.
    /// </summary>
    SwapNotFinished = 34,

    /// <summary>
    /// The update's files could not be written, or what an earlier update left could not be deleted.
    /// </summary>
    CouldNotWrite = 35

    #endregion
}
