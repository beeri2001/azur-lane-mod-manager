namespace AzurLaneModManager.DesktopApp.ApiIntegration.FetchableResources;

/// <summary>
/// What the progress of the mod server's fetchable resources is about: its operations in the progress service.
/// </summary>
public enum FetchableResourceProgressKind
{
    #region Fetching

    /// <summary>
    /// The mod server fetches its outdated resources; it does not tell how far it is, so the operation has no steps.
    /// </summary>
    Refresh = 10

    #endregion
}
