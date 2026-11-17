namespace AzurLaneModManager.Api.Server;

/// <summary>
/// What the program the server runs in can do, as that program tells it (<see cref="ApiServer.Factory"/>).
/// </summary>
public sealed class ServerHost
{
    /// <summary>
    /// Whether the program follows an update request (<see cref="ServerUpdateService"/>): only the tray program of a release does, which has its launcher one
    ///  directory up.
    /// </summary>
    public bool CanUpdateItself { get; }

    public ServerHost(bool canUpdateItself)
    {
        CanUpdateItself = canUpdateItself;
    }
}
