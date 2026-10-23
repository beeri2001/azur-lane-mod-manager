using AzurLaneModManager.Events;

namespace AzurLaneModManager.Ships;

/// <summary>
/// The app knows another version of the game's ships (<see cref="ShipService.Show"/>); whatever shows ship names shows
/// them again.
/// </summary>
public sealed class ShipsChanged : AppEvent
{
    public ShipIndex Index { get; }

    public ShipsChanged(ShipIndex index)
    {
        Index = index;
    }
}
