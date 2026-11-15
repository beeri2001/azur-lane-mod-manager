using AzurLaneModManager.Events;

namespace AzurLaneModManager.ShipsAndCharacters;

/// <summary>
/// The app knows another version of the game's ships or of its characters (<see cref="ShipAndCharacterService"/>); whatever shows their names shows them again.
/// </summary>
public sealed class ShipsAndCharactersChanged : AppEvent
{
    public ShipAndCharacterIndex Index { get; }

    public ShipsAndCharactersChanged(ShipAndCharacterIndex index)
    {
        Index = index;
    }
}
