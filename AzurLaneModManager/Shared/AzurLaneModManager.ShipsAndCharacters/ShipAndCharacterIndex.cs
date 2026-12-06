using System.Globalization;
using AzurLaneModManager.Characters;
using AzurLaneModManager.Ships;

namespace AzurLaneModManager.ShipsAndCharacters;

/// <summary>
/// One version of the game's ships and of its characters that are not ships, together, for whatever a mod can be of: a mod links to ships and characters by the
///  game's ids, which they do not share.
/// It looks them up by id and searches them by name.
/// It never changes; a new version of either is a new index.
/// </summary>
public sealed class ShipAndCharacterIndex
{
    // Case, accents, kana type and full or half width do not matter, as a user types a name.
    private const CompareOptions ForgivingComparison = CompareOptions.IgnoreCase | CompareOptions.IgnoreNonSpace | CompareOptions.IgnoreKanaType | CompareOptions.IgnoreWidth;

    private static readonly CompareInfo Comparer = CultureInfo.InvariantCulture.CompareInfo;

    public ShipIndex Ships { get; }

    public CharacterIndex Characters { get; }

    /// <summary>
    /// Whether both the ships and the characters hold some: an app knows no ships or no characters until it has read that list from the mod server, and the mod
    ///  server holds none until it has fetched that list once.
    /// </summary>
    public bool HasShipsAndCharacters =>
        Ships.Ships.Count > 0 && Characters.Characters.Count > 0;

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

    /// <summary>
    /// The ids of the ships and characters whose English or Japanese name contains every word of <paramref name="text"/>, in any order, with case, accents, kana
    ///  type and width ignored: first those with a name that starts with the whole text, then the others, each by id.
    /// An empty text finds every ship and character.
    /// </summary>
    public IReadOnlyList<int> Search(string text)
    {
        string trimmedText = text.Trim();
        string[] words = trimmedText.Split(' ', StringSplitOptions.RemoveEmptyEntries);

        IEnumerable<(int Id, string?[] Names)> shipQuery =
            from ship in Ships.Ships
            select (ship.Id, new[] { ship.EnglishName, ship.JapaneseName });

        IEnumerable<(int Id, string?[] Names)> characterQuery =
            from character in Characters.Characters
            select (character.Id, new[] { character.EnglishName, character.JapaneseName });

        IEnumerable<int> query =
            from shipOrCharacter in shipQuery.Concat(characterQuery)
            let names = shipOrCharacter.Names.OfType<string>().ToArray()
            where words.All(word => names.Any(name => Comparer.IndexOf(name, word, ForgivingComparison) >= 0))
            orderby names.Any(name => Comparer.IsPrefix(name, trimmedText, ForgivingComparison)) descending, shipOrCharacter.Id
            select shipOrCharacter.Id;

        return query.ToList();
    }
}
