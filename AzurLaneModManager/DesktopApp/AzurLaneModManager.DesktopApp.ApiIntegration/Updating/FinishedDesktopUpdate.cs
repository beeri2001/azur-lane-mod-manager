namespace AzurLaneModManager.DesktopApp.ApiIntegration.Updating;

/// <summary>
/// How the update started before this start of the desktop app ended (<see cref="DesktopUpdateService.TakeFinishedUpdate"/>).
/// </summary>
public enum FinishedDesktopUpdate
{
    #region No update

    /// <summary>
    /// No update was started, or its result was already taken.
    /// </summary>
    None = 10,

    #endregion

    #region An update was started

    /// <summary>
    /// This build is the version the update went to.
    /// </summary>
    Updated = 20,

    /// <summary>
    /// This build is not the version the update went to, so the update did not go through.
    /// </summary>
    Failed = 21

    #endregion
}
