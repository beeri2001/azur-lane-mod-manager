namespace AzurLaneModManager.Releases;

/// <summary>
/// A release's program that has its own launcher, and is updated by it.
/// A launcher's is set when it is built (its project's LaunchedProgram property).
/// </summary>
public enum LaunchedProgram
{
    #region The release's programs

    DesktopApp = 10,
    ModServer = 11,

    #endregion
}
