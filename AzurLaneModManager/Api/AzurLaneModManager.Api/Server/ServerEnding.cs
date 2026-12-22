namespace AzurLaneModManager.Api.Server;

/// <summary>
/// How the server was asked to end: the program it runs in then ends too, or starts a new one.
/// </summary>
public enum ServerEnding
{
    #region Endings

    Stop = 10,
    Restart = 11,

    /// <summary>
    /// A new version is unpacked: the program ends, and its start script starts that version (<see cref="StandaloneServerUpdater"/>).
    /// </summary>
    Update = 12

    #endregion
}
