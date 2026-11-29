namespace AzurLaneModManager.DesktopApp.ApiIntegration.Updating;

/// <summary>
/// What the mod server answered when it was asked to update itself (<see cref="DesktopUpdateService.AskModServerToUpdateAsync"/>).
/// </summary>
public enum ModServerUpdateAnswer
{
    #region Updating

    /// <summary>
    /// The mod server starts its update.
    /// </summary>
    Updating = 10,

    #endregion

    #region Not updating

    /// <summary>
    /// The mod server has no newer release's zip ready.
    /// </summary>
    NoNewerZip = 20,

    /// <summary>
    /// The mod server cannot update itself, so it has to be updated by hand.
    /// </summary>
    CannotUpdateItself = 21,

    /// <summary>
    /// The mod server could not be reached, or failed.
    /// </summary>
    Failed = 22

    #endregion
}
