namespace AzurLaneModManager.Api.Tray;

/// <summary>
/// What the Api in the tray program is doing.
/// </summary>
public enum TrayServerState
{
    #region Working

    Starting = 10,
    Running = 11,

    #endregion

    #region Failed

    /// <summary>
    /// Another program already listens on the Api's port (often an Api started another way).
    /// </summary>
    PortInUse = 20,

    /// <summary>
    /// Starting failed for another reason, such as a setting that is not valid.
    /// </summary>
    CouldNotStart = 21,

    #endregion
}
