namespace AzurLaneModManager.Api.Server;

/// <summary>
/// How the server was asked to end: the program it runs in then ends too, or starts a new one.
/// </summary>
public enum ServerEnding
{
    #region Endings

    Stop = 10,
    Restart = 11

    #endregion
}
