using AzurLaneModManager.Characters;
using AzurLaneModManager.Events;
using AzurLaneModManager.Ships;
using AzurLaneModManager.ShipsAndCharacters;

namespace AzurLaneModManager.Tests.Support.ShipsAndCharacters;

/// <summary>
/// <see cref="TestShips"/>' ships and <see cref="TestCharacters"/>' characters together, as the importer, search and the apps look them up.
/// </summary>
public static class TestShipsAndCharacters
{
    public static readonly ShipAndCharacterIndex Index = new ShipAndCharacterIndex(TestShips.Index, TestCharacters.Index);

    /// <summary>
    /// A <see cref="ShipAndCharacterService"/> that knows <see cref="TestShips"/>' ships and <see cref="TestCharacters"/>' characters, for a part that reads them from it.
    /// </summary>
    public static ShipAndCharacterService CreateService() =>
        CreateService(TestShips.Index, TestCharacters.Index);

    /// <summary>
    /// A <see cref="ShipAndCharacterService"/> that knows a test's own <paramref name="ships"/>, without any character.
    /// </summary>
    public static ShipAndCharacterService CreateService(ShipIndex ships) =>
        CreateService(ships, new CharacterIndex([]));

    /// <summary>
    /// A <see cref="ShipAndCharacterService"/> that knows a test's own <paramref name="ships"/> and <paramref name="characters"/>.
    /// Each service has its own event bus, so no test sees another one's changes; a failing handler fails the test.
    /// </summary>
    public static ShipAndCharacterService CreateService(ShipIndex ships, CharacterIndex characters)
    {
        EventBus eventBus = new EventBus(null, exception => throw exception);
        ShipService shipService = new ShipService(eventBus);
        CharacterService characterService = new CharacterService(eventBus);
        shipService.Show(ships.Ships);
        characterService.Show(characters.Characters);

        return new ShipAndCharacterService(shipService, characterService, eventBus);
    }
}
