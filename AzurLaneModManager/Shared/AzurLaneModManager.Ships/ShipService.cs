using AzurLaneModManager.Events;

namespace AzurLaneModManager.Ships;

/// <summary>
/// The ships an app knows at the moment, as a <see cref="ShipIndex"/>; none until the app has some to show. Each app
/// fills it from where it gets its ships (the desktop app from the mod server, the phone from its own copy).
/// </summary>
public sealed class ShipService
{
    private readonly IEventBus _eventBus;
    private volatile ShipIndex _index = new ShipIndex([]);

    public ShipService(IEventBus eventBus)
    {
        _eventBus = eventBus;
    }

    public ShipIndex Index => _index;

    /// <summary>
    /// Know <paramref name="ships"/> from now on, instead of the ships known before, and publish
    /// <see cref="ShipsChanged"/>.
    /// </summary>
    public void Show(IEnumerable<Ship> ships)
    {
        ShipIndex index = new ShipIndex(ships);
        _index = index;
        _eventBus.Publish(new ShipsChanged(index));
    }
}
