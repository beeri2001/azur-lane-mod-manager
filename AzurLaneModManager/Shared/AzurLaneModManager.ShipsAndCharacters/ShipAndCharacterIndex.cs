using AzurLaneModManager.Characters;
using AzurLaneModManager.Ships;

namespace AzurLaneModManager.ShipsAndCharacters;

/// <summary>
/// One version of the game's ships and of its characters that are no ships, together, for whatever a mod can be of: a mod links to ships and characters by the
///  game's ids, which they do not share.
/// It never changes; a new version of either is a new index.
/// </summary>
public sealed class ShipAndCharacterIndex
{
    public ShipIndex Ships { get; }

    public CharacterIndex Characters { get; }

    public ShipAndCharacterIndex(ShipIndex ships, CharacterIndex characters)
    {
        Ships = ships;
        Characters = characters;
    }

    /// <summary>
    /// The name of the ship, or else the character, with the game's id <paramref name="id"/>: its English name, or its Japanese name when it has no English one; null
    ///  when there is no such ship or character, or it has no name.
    /// </summary>
    public string? FindName(int id) =>
        Ships.FindShip(id) is null ? Characters.FindName(id) : Ships.FindName(id);

    /// <summary>
    /// The names of the ship, or else the character, with the game's id <paramref name="id"/>; null when there is no such ship or character.
    /// </summary>
    public ShipOrCharacterNames? FindNames(int id)
    {
        Ship? ship = Ships.FindShip(id);
        if (ship is not null)
            return new ShipOrCharacterNames(ship.EnglishName, ship.JapaneseName);

        Character? character = Characters.FindCharacter(id);

        return character is null ? null : new ShipOrCharacterNames(character.EnglishName, character.JapaneseName);
    }
}
