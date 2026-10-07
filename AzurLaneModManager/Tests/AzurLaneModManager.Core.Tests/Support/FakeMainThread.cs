using System.Collections.Concurrent;

namespace AzurLaneModManager.Core.Tests.Support;

/// <summary>
/// A fake app main thread for <see cref="AzurLaneModManager.Core.Events.EventBus"/> tests: one dedicated thread that
/// runs whatever is posted to it, in order.
/// </summary>
internal sealed class FakeMainThread : IDisposable
{
    private readonly BlockingCollection<Action> _queue = new();
    private readonly ManualResetEventSlim _started = new();
    private readonly Thread _thread;
    private int _managedThreadId;

    public FakeMainThread()
    {
        _thread = new Thread(Run) { IsBackground = true };
        _thread.Start();

        if (!_started.Wait(TimeSpan.FromSeconds(30)))
            throw new TimeoutException("The fake main thread did not start in time.");
    }

    public int ManagedThreadId => _managedThreadId;

    public void Post(Action action) =>
        _queue.Add(action);

    public void Dispose()
    {
        _queue.CompleteAdding();
        _thread.Join();
    }

    private void Run()
    {
        _managedThreadId = Environment.CurrentManagedThreadId;
        _started.Set();

        foreach (Action action in _queue.GetConsumingEnumerable())
            action();
    }
}
