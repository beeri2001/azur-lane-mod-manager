namespace AzurLaneModManager.Releases;

/// <summary>
/// A release's program that has its own launcher, and is updated by it.
/// A Windows launcher's is set when it is built (its project's LaunchedProgram property).
/// </summary>
public enum LaunchedProgram
{
    #region The Windows release's programs

    DesktopApp = 10,
    ModServer = 11,

    #endregion

    #region The Linux releases' program

    /// <summary>
    /// The mod server on its own, whose launcher is the start script (<see cref="StartScript"/>).
    /// </summary>
    LinuxModServer = 20

    #endregion
}
