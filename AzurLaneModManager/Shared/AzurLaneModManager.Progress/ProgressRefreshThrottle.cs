using AzurLaneModManager.Events;

namespace AzurLaneModManager.Progress;

/// <summary>
/// Turns the stream of <see cref="ProgressChanged"/> events into main-thread refreshes, keeping at most one refresh waiting however many events arrive.
/// The refresh reads the latest snapshot from the <see cref="IProgressService"/> itself, so the events that were folded into it lose nothing.
/// Dispose it to stop listening.
/// </summary>
public sealed class ProgressRefreshThrottle : IDisposable
{
    private readonly Action<Action> _runOnMainThread;
    private readonly Action _refresh;
    private readonly Action<Exception> _reportFailure;
    private readonly IDisposable _subscription;
    private bool _isRefreshWaiting;
    private volatile bool _isDisposed;

    /// <param name="eventBus">The bus the <see cref="IProgressService"/> publishes its <see cref="ProgressChanged"/> on.</param>
    /// <param name="runOnMainThread">
    /// Runs the given action on the app's main thread, later (for example MAUI's MainThread.BeginInvokeOnMainThread).
    /// </param>
    /// <param name="refresh">Reads the progress from the <see cref="IProgressService"/> and shows it.</param>
    /// <param name="reportFailure">Where a failure of <paramref name="refresh"/> is reported.</param>
    public ProgressRefreshThrottle(IEventBus eventBus, Action<Action> runOnMainThread, Action refresh, Action<Exception> reportFailure)
    {
        _runOnMainThread = runOnMainThread;
        _refresh = refresh;
        _reportFailure = reportFailure;

        // On the publishing thread: the handler only sets a flag, so it is cheap for the publisher.
        _subscription = eventBus.Subscribe<ProgressChanged>(OnProgressChanged, EventDelivery.OnPublishingThread);
    }

    /// <summary>
    /// Stop listening.
    /// A refresh that was already handed to the main thread does nothing when it runs.
    /// </summary>
    public void Dispose()
    {
        _isDisposed = true;
        _subscription.Dispose();
    }

    private void OnProgressChanged(ProgressChanged progressChanged)
    {
        // Only the event that changes the flag from false to true hands a refresh over; the others are folded into it.
        if (Interlocked.Exchange(ref _isRefreshWaiting, true))
            return;

        _runOnMainThread(RunRefresh);
    }

    private void RunRefresh()
    {
        if (_isDisposed)
            return;

        // Cleared before refreshing, so an event that arrives while the refresh runs hands over a new one.
        Volatile.Write(ref _isRefreshWaiting, false);
        try
        {
            _refresh();
        }
        catch (Exception exception)
        {
            // It runs from the app's main loop, where nothing can catch it.
            _reportFailure(exception);
        }
    }
}
