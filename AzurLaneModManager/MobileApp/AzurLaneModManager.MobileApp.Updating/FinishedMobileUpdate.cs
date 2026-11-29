namespace AzurLaneModManager.MobileApp.Updating;

/// <summary>
/// How the update started before this start of the app ended (<see cref="MobileUpdateService.TakeFinishedUpdate"/>).
/// </summary>
public enum FinishedMobileUpdate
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
