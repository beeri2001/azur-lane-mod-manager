namespace AzurLaneModManager.Core.Events;

/// <summary>
/// On which thread a subscriber's handler runs.
/// </summary>
public enum EventDelivery
{
    /// <summary>
    /// On the thread that publishes the event, before <see cref="IEventBus.Publish{TEvent}"/> returns.
    /// </summary>
    OnPublishingThread,

    /// <summary>
    /// On the app's main (UI) thread, later, whichever thread published the event. Only available when the bus was given
    /// a way to reach the main thread.
    /// </summary>
    OnMainThread
}
