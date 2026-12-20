using AzurLaneModManager.ApiContract;

namespace AzurLaneModManager.ApiSearch.Discovery;

/// <summary>
/// Where an app's search for the Api stands.
/// </summary>
public enum ApiDiscoveryState
{
    #region Not started

    NotStarted = 10,

    #endregion

    #region Running

    Searching = 20,

    /// <summary>
    /// Nothing answered, so the app started the Api that ships with it and waits for it to answer (the desktop app only).
    /// </summary>
    Starting = 21,

    #endregion

    #region Finished

    Found = 30,
    NotFound = 31,

    /// <summary>
    /// The Api answered, but it was built from another commit than the app (<see cref="AppBuild.Commit"/>), so the app does not use it: the older of the two is to be updated.
    /// </summary>
    OtherVersion = 32,

    /// <summary>
    /// The app may not reach the local network until the user gives it Android's permission for that (the mobile app only).
    /// </summary>
    PermissionRequired = 33

    #endregion
}
