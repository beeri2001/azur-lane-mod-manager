namespace AzurLaneModManager.Progress.Tests.Support;

/// <summary>
/// A fake main thread that runs nothing by itself: <see cref="Post"/> queues an action, and a test decides when the queued actions run with <see cref="RunPending"/>.
/// It has no threads of its own, so a test controls the order exactly.
/// </summary>
internal sealed class ManualMainThread
{
    private readonly Lock _lock = new();
    private readonly Queue<Action> _pending = [];

    /// <summary>
    /// How many actions are queued and have not run yet.
    /// </summary>
    public int PendingCount
    {
        get
        {
            lock (_lock)
            {
                return _pending.Count;
            }
        }
    }

    /// <summary>
    /// Queue <paramref name="action"/> to run at the next <see cref="RunPending"/>.
    /// Safe to call from any thread.
    /// </summary>
    public void Post(Action action)
    {
        lock (_lock)
        {
            _pending.Enqueue(action);
        }
    }

    /// <summary>
    /// Run the actions that are queued now, in order.
    /// Actions they post stay queued for the next call.
    /// </summary>
    public void RunPending()
    {
        Action[] actions;
        lock (_lock)
        {
            actions = _pending.ToArray();
            _pending.Clear();
        }

        foreach (Action action in actions)
            action();
    }
}
