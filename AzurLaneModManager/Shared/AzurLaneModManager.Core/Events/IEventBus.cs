namespace AzurLaneModManager.Core.Events;

/// <summary>
/// Lets parts of an app tell each other that something happened without knowing about each other: the publisher
/// publishes an <see cref="AppEvent"/>, and everything that subscribed to that event type is called.
/// </summary>
public interface IEventBus
{
    /// <summary>
    /// Call every handler subscribed to <typeparamref name="TEvent"/> (exactly this type). A handler that throws is
    /// reported and does not stop the others or the publisher.
    /// </summary>
    void Publish<TEvent>(TEvent appEvent) where TEvent : AppEvent;

    /// <summary>
    /// Call <paramref name="handler"/> for every <typeparamref name="TEvent"/> that is published from now on. Dispose
    /// the result to unsubscribe.
    /// </summary>
    /// <exception cref="InvalidOperationException">
    /// <see cref="EventDelivery.OnMainThread"/> was asked for, but this bus has no way to reach a main thread.
    /// </exception>
    IDisposable Subscribe<TEvent>(Action<TEvent> handler, EventDelivery delivery = EventDelivery.OnPublishingThread) where TEvent : AppEvent;

    /// <summary>
    /// The same for a handler that does asynchronous work. The bus starts it and does not wait for it; when the returned
    /// task fails, the failure is reported like an exception thrown by a normal handler.
    /// </summary>
    IDisposable Subscribe<TEvent>(Func<TEvent, Task> handler, EventDelivery delivery = EventDelivery.OnPublishingThread) where TEvent : AppEvent;
}
