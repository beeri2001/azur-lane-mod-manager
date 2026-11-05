namespace AzurLaneModManager.DesktopApp.ModEditing.Results;

/// <summary>
/// How deleting a mod ended (<see cref="ModEditService.DeleteAsync(AzurLaneModManager.ApiContract.Discovery.DiscoveredApi, Guid)"/>).
/// </summary>
public enum ModDeleteOutcome
{
    #region Deleted

    /// <summary>
    /// The mod is gone: deleted now, or already.
    /// </summary>
    Deleted = 10,

    #endregion

    #region Refused by the mod server

    /// <summary>
    /// A file of the mod is in use (a phone downloading it, for example), so the mod stays.
    /// </summary>
    InUse = 20,

    #endregion

    #region Failed

    /// <summary>
    /// The mod server could not be reached, did not answer in time, or failed otherwise.
    /// </summary>
    Failed = 30

    #endregion
}
