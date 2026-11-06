namespace AzurLaneModManager.Events;

/// <summary>
/// The <see cref="IEventBus"/>: keeps the subscriptions per event type and is safe to use from any thread.
/// A handler may subscribe or unsubscribe while an event is being published; that only counts from the next event.
/// </summary>
public sealed class EventBus : IEventBus
{
    private readonly Lock _lock = new();
    private readonly Dictionary<Type, Subscription[]> _subscriptionsByType = [];
    private readonly Action<Action>? _runOnMainThread;
    private readonly Action<Exception> _handlerFailed;

    /// <param name="runOnMainThread">
    /// Runs the given action on the app's main thread (for example MAUI's MainThread.BeginInvokeOnMainThread), or null when the app has no main thread to reach, in
    ///  which case <see cref="EventDelivery.OnMainThread"/> is refused.
    /// </param>
    /// <param name="handlerFailed">Called with the exception of a handler that threw (for example to log it).</param>
    public EventBus(Action<Action>? runOnMainThread, Action<Exception> handlerFailed)
    {
        _runOnMainThread = runOnMainThread;
        _handlerFailed = handlerFailed;
    }

    public void Publish<TEvent>(TEvent appEvent) where TEvent : AppEvent
    {
        foreach (Subscription subscription in GetSubscriptions(typeof(TEvent)))
            subscription.Deliver(appEvent, _handlerFailed);
    }

    public IDisposable Subscribe<TEvent>(Action<TEvent> handler, EventDelivery delivery = EventDelivery.OnPublishingThread) where TEvent : AppEvent
    {
        return Subscribe<TEvent>(HandleAsync, delivery);

        Task HandleAsync(TEvent appEvent)
        {
            handler(appEvent);
            return Task.CompletedTask;
        }
    }

    public IDisposable Subscribe<TEvent>(Func<TEvent, Task> handler, EventDelivery delivery = EventDelivery.OnPublishingThread) where TEvent : AppEvent
    {
        Action<Action>? runOn = null;
        if (delivery == EventDelivery.OnMainThread)
        {
            runOn = _runOnMainThread
                ?? throw new InvalidOperationException("The event was asked for on the main thread, but this event bus has no way to reach a main thread.");
        }

        Subscription subscription = new(this, typeof(TEvent), appEvent => handler((TEvent)appEvent), runOn);
        lock (_lock)
        {
            Subscription[] current = _subscriptionsByType.GetValueOrDefault(typeof(TEvent)) ?? [];
            _subscriptionsByType[typeof(TEvent)] = [.. current, subscription];
        }

        return subscription;
    }

    private Subscription[] GetSubscriptions(Type eventType)
    {
        lock (_lock)
        {
            return _subscriptionsByType.GetValueOrDefault(eventType) ?? [];
        }
    }

    private void Unsubscribe(Type eventType, Subscription subscription)
    {
        lock (_lock)
        {
            if (!_subscriptionsByType.TryGetValue(eventType, out Subscription[]? current))
                return;

            IEnumerable<Subscription> query =
                from existing in current
                where existing != subscription
                select existing;

            _subscriptionsByType[eventType] = query.ToArray();
        }
    }

    // What Subscribe returns: disposing it unsubscribes.
    private sealed class Subscription : IDisposable
    {
        private readonly EventBus _eventBus;
        private readonly Type _eventType;
        private readonly Func<AppEvent, Task> _handler;
        private readonly Action<Action>? _runOn;

        public Subscription(EventBus eventBus, Type eventType, Func<AppEvent, Task> handler, Action<Action>? runOn)
        {
            _eventBus = eventBus;
            _eventType = eventType;
            _handler = handler;
            _runOn = runOn;
        }

        public void Deliver(AppEvent appEvent, Action<Exception> handlerFailed)
        {
            if (_runOn is null)
                Invoke();
            else
                _runOn(Invoke);

            void Invoke()
            {
                try
                {
                    // Not awaited: the bus does not wait for a handler's asynchronous work, it only reports it failing.
                    _handler(appEvent).ContinueWith(ReportFailure, TaskContinuationOptions.OnlyOnFaulted | TaskContinuationOptions.ExecuteSynchronously);
                }
                catch (Exception exception)
                {
                    handlerFailed(exception);
                }
            }

            void ReportFailure(Task task) =>
                handlerFailed(task.Exception!.GetBaseException());
        }

        public void Dispose() =>
            _eventBus.Unsubscribe(_eventType, this);
    }
}
