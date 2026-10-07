namespace AzurLaneModManager.Core.Events;

/// <summary>
/// The base class of everything that is published on the <see cref="IEventBus"/>. An event describes something that has
/// happened (past tense, for example "the sync state changed") and carries what a subscriber needs to react to it.
/// </summary>
public abstract class AppEvent
{
}
