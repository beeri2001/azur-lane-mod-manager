using AzurLaneModManager.Api.Updates;

namespace AzurLaneModManager.Api.Server;

/// <summary>
/// Whether the server was asked, through its routes, to update itself, with the newer release's file to update from.
/// The server does not update itself: the program it runs in (the tray program, or on Linux the Api on its own) waits for <see cref="Requested"/>, unpacks its part of the
///  release's file while the server runs on, and only then ends.
/// </summary>
public sealed class ServerUpdateService : IDisposable
{
    private readonly Lock _lock = new Lock();

    // Asynchronous continuations, so the program unpacking the file never runs inside the request that asked for it.
    private TaskCompletionSource<ReadyReleaseFile> _requested = CreateRequest();
    private bool _released;

    /// <summary>
    /// Completes with the file of the first update asked for; a later request changes nothing, since the update is already being started.
    /// It is cancelled when the service is released without a request, so a program waiting for it is not left waiting for a server it no longer runs.
    /// </summary>
    public Task<ReadyReleaseFile> Requested
    {
        get
        {
            lock (_lock)
                return _requested.Task;
        }
    }

    /// <summary>
    /// Asks for the update from <paramref name="releaseFile"/>, unless an update was already asked for.
    /// </summary>
    public void Request(ReadyReleaseFile releaseFile)
    {
        lock (_lock)
            _requested.TrySetResult(releaseFile);
    }

    /// <summary>
    /// After an update that could not be started (its unpacking failed): a later request is followed again, through a new <see cref="Requested"/>.
    /// Nothing changes while no update was asked for yet, nor once the service is released: <see cref="Requested"/> then stays cancelled.
    /// </summary>
    public void AllowAnotherRequest()
    {
        lock (_lock)
        {
            if (_requested.Task.IsCompleted && !_released)
                _requested = CreateRequest();
        }
    }

    // Requested is cancelled from then on; a program that already got its request keeps it.
    public void Dispose()
    {
        lock (_lock)
        {
            _released = true;
            if (!_requested.TrySetCanceled())
            {
                _requested = CreateRequest();
                _requested.SetCanceled();
            }
        }
    }

    private static TaskCompletionSource<ReadyReleaseFile> CreateRequest() =>
        new TaskCompletionSource<ReadyReleaseFile>(TaskCreationOptions.RunContinuationsAsynchronously);
}
