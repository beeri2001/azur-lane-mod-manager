using AzurLaneModManager.FetchableResources.Reading;

namespace AzurLaneModManager.Characters.Fetching;

/// <summary>
/// Reads a character data file: JSON with the data's format and version and its characters, each with its paintings and outfits, in <see cref="CharacterData"/>'s
///  shape (camelCase names).
/// Besides what every fetchable resource's file must be (<see cref="FetchableResourceReader{TData}"/>), it refuses character data without characters, with a
///  character without paintings or whose main painting is none of them, with a painting or outfit of no painting key, with two characters of the same id, or with a
///  painting key that is also another painting's or an outfit's (letter case ignored, as the suite looks keys up).
/// Each character's paintings and outfits are given its id (<see cref="CharacterPainting.CharacterId"/>).
/// </summary>
public sealed class CharacterDataReader : FetchableResourceReader<CharacterData>
{
    /// <summary>
    /// The highest format of character data this build reads.
    /// </summary>
    public const int HighestFormat = 1;

    // The properties a file must have.
    // The names may be missing (a character or outfit not on that server), and so may a character's outfits.
    private static readonly Dictionary<Type, HashSet<string>> RequiredProperties = new Dictionary<Type, HashSet<string>>
    {
        [typeof(CharacterData)] = [nameof(CharacterData.Version), nameof(CharacterData.Characters)],
        [typeof(Character)] = [nameof(Character.Id), nameof(Character.MainPaintingKey), nameof(Character.Paintings)],
        [typeof(CharacterPainting)] = [nameof(CharacterPainting.PaintingKey)],
        [typeof(CharacterOutfit)] = [nameof(CharacterOutfit.PaintingKey)]
    };

    public CharacterDataReader() : base("character data", HighestFormat, RequiredProperties, [])
    {
    }

    protected override void CheckData(CharacterData data)
    {
        if (data.Characters is null)
            throw new InvalidDataException("The character data has no characters.");

        HashSet<int> characterIds = [];
        HashSet<string> paintingKeys = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (Character? character in data.Characters)
        {
            if (character is null || character.Paintings is null || character.Paintings.Count == 0 || character.Outfits is null)
                throw new InvalidDataException("The character data has a character without paintings, or with empty outfits.");
            if (!characterIds.Add(character.Id))
                throw new InvalidDataException($"More than one character has the id {character.Id}.");

            foreach (CharacterPainting? painting in character.Paintings)
            {
                if (painting is null)
                    throw new InvalidDataException($"Character {character.Id} has an empty painting.");

                AddPaintingKey(paintingKeys, painting.PaintingKey, character.Id);
                painting.CharacterId = character.Id;
            }

            foreach (CharacterOutfit? outfit in character.Outfits)
            {
                if (outfit is null)
                    throw new InvalidDataException($"Character {character.Id} has an empty outfit.");

                AddPaintingKey(paintingKeys, outfit.PaintingKey, character.Id);
                outfit.CharacterId = character.Id;
            }

            if (!character.Paintings.Any(painting => painting.PaintingKey == character.MainPaintingKey))
                throw new InvalidDataException($"Character {character.Id} has the main painting key {character.MainPaintingKey}, which is none of its paintings.");
        }
    }

    private static void AddPaintingKey(HashSet<string> paintingKeys, string paintingKey, int characterId)
    {
        if (string.IsNullOrWhiteSpace(paintingKey))
            throw new InvalidDataException($"Character {characterId} has a painting or outfit of no painting key.");
        if (!paintingKeys.Add(paintingKey))
            throw new InvalidDataException($"The painting key {paintingKey} of character {characterId} is another painting's or an outfit's.");
    }
}
