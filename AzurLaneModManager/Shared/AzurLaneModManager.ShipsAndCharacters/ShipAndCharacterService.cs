using AzurLaneModManager.Characters;
using AzurLaneModManager.Events;
using AzurLaneModManager.Ships;

namespace AzurLaneModManager.ShipsAndCharacters;

/// <summary>
/// The ships and characters an app knows at the moment, together (<see cref="ShipAndCharacterIndex"/>), for what shows or looks up what a mod is of without caring
///  whether that is a ship or a character.
/// It follows <see cref="ShipService"/> and <see cref="CharacterService"/>: each time either knows another version, it publishes
///  <see cref="ShipsAndCharactersChanged"/> with both.
/// </summary>
public sealed class ShipAndCharacterService
{
    private readonly ShipService _shipService;
    private readonly CharacterService _characterService;
    private readonly IEventBus _eventBus;
    private readonly Lock _indexLock = new();
    private volatile ShipAndCharacterIndex _index;

    public ShipAndCharacterService(ShipService shipService, CharacterService characterService, IEventBus eventBus)
    {
        _shipService = shipService;
        _characterService = characterService;
        _eventBus = eventBus;

        // Subscribed first, so a change while the first index is built is not missed: the index below reads both services anew in any case.
        eventBus.Subscribe<ShipsChanged>(_ => Update());
        eventBus.Subscribe<CharactersChanged>(_ => Update());
        lock (_indexLock)
            _index = new ShipAndCharacterIndex(shipService.Index, characterService.Index);
    }

    public ShipAndCharacterIndex Index => _index;

    // Both services' indexes are read anew, under the lock, so a change of the ships and one of the characters at the same moment never leave out either.
    private void Update()
    {
        lock (_indexLock)
        {
            ShipAndCharacterIndex index = new ShipAndCharacterIndex(_shipService.Index, _characterService.Index);
            _index = index;
            _eventBus.Publish(new ShipsAndCharactersChanged(index));
        }
    }
}
