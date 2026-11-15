namespace AzurLaneModManager.Characters;

/// <summary>
/// One version of the game's characters that are not ships, to look them up: a character by its id, and its paintings and outfits by their painting keys.
/// It never changes; a new version of the characters is a new index.
/// </summary>
public sealed class CharacterIndex
{
    private readonly Dictionary<int, Character> _charactersById;
    private readonly Dictionary<string, CharacterPainting> _paintingsByKey;
    private readonly Dictionary<string, CharacterOutfit> _outfitsByKey;

    /// <summary>
    /// Every character, ordered by id.
    /// </summary>
    public IReadOnlyList<Character> Characters { get; }

    public CharacterIndex(IEnumerable<Character> characters)
    {
        IEnumerable<Character> query =
            from character in characters
            orderby character.Id
            select character;

        Characters = query.ToList();

        _charactersById = Characters.ToDictionary(character => character.Id);

        IEnumerable<CharacterPainting> paintingQuery =
            from character in Characters
            from painting in character.Paintings
            select painting;

        _paintingsByKey = paintingQuery.ToDictionary(painting => painting.PaintingKey, StringComparer.OrdinalIgnoreCase);

        IEnumerable<CharacterOutfit> outfitQuery =
            from character in Characters
            from outfit in character.Outfits
            select outfit;

        _outfitsByKey = outfitQuery.ToDictionary(outfit => outfit.PaintingKey, StringComparer.OrdinalIgnoreCase);
    }

    /// <summary>
    /// The character with the game's id <paramref name="id"/>, or null when there is none.
    /// </summary>
    public Character? FindCharacter(int id) =>
        _charactersById.GetValueOrDefault(id);

    /// <summary>
    /// The name of the character with the game's id <paramref name="characterId"/>: its English name, or its Japanese name when it has no English one; null when there
    ///  is no such character, or it has no name.
    /// </summary>
    public string? FindName(int characterId)
    {
        Character? character = FindCharacter(characterId);

        return character?.EnglishName ?? character?.JapaneseName;
    }

    /// <summary>
    /// The character's own painting whose painting key is <paramref name="paintingKey"/> (letter case ignored), or null when there is none.
    /// </summary>
    public CharacterPainting? FindPainting(string paintingKey) =>
        _paintingsByKey.GetValueOrDefault(paintingKey);

    /// <summary>
    /// The character's outfit whose painting key is <paramref name="paintingKey"/> (letter case ignored), or null when there is none.
    /// </summary>
    public CharacterOutfit? FindOutfit(string paintingKey) =>
        _outfitsByKey.GetValueOrDefault(paintingKey);
}
