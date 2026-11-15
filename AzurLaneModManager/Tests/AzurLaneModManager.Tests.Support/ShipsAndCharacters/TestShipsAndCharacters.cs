using AzurLaneModManager.Characters;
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
    /// A test's own <paramref name="ships"/>, without any character.
    /// </summary>
    public static ShipAndCharacterIndex WithShips(ShipIndex ships) =>
        new ShipAndCharacterIndex(ships, new CharacterIndex([]));
}
