namespace AzurLaneModManager.Api.Server;

/// <summary>
/// Whether the server was asked to end: through its routes, to stop or restart, or for an update that is unpacked (<see cref="StandaloneServerUpdater"/>).
/// The server does not end itself: the program it runs in waits for <see cref="Requested"/> and stops it (<see cref="ApiServer.RunAsync"/>, the tray program).
/// </summary>
public sealed class ServerEndingService : IDisposable
{
    // Asynchronous continuations, so the program stopping the server never runs inside the request that asked for it.
    private readonly TaskCompletionSource<ServerEnding> _requested = new TaskCompletionSource<ServerEnding>(TaskCreationOptions.RunContinuationsAsynchronously);

    /// <summary>
    /// Completes with the first ending asked for; a later request changes nothing, since the server is already ending.
    /// It is cancelled when the service is released without a request, so a program waiting for it is not left waiting for a server it no longer runs.
    /// </summary>
    public Task<ServerEnding> Requested => _requested.Task;

    /// <summary>
    /// Asks for <paramref name="ending"/>, unless an ending was already asked for.
    /// </summary>
    public void Request(ServerEnding ending) =>
        _requested.TrySetResult(ending);

    public void Dispose() =>
        _requested.TrySetCanceled();
}
