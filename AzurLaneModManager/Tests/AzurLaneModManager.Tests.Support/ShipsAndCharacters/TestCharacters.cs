using AzurLaneModManager.Characters;

namespace AzurLaneModManager.Tests.Support.ShipsAndCharacters;

/// <summary>
/// Two of the game's characters that are not ships, with their real ids, names and some of their painting keys, for the tests of what the suite does with such a
///  character's paintings.
/// </summary>
public static class TestCharacters
{
    public const int TB = 990002;
    public const int Explorer = 990003;

    /// <summary>
    /// The characters above.
    /// </summary>
    public static readonly CharacterIndex Index = new CharacterIndex(CreateCharacters());

    /// <summary>
    /// A made-up character instead of the ones above, whose paintings no test's files hold: for a test of a character the list does not know, such as one the game
    ///  added after the list was published.
    /// </summary>
    public static readonly CharacterIndex OtherCharacterIndex = new CharacterIndex(
        [CreateCharacter(999999, "Stand-in", "Stand-in", "standin1_1", ["standin1_1"], ("standin1_2", "Stand-in Outfit"))]);

    /// <summary>
    /// The characters above, created anew for each call so a test may change them.
    /// </summary>
    public static List<Character> CreateCharacters() =>
    [
        CreateCharacter(TB, "TB", "TB", "linghangyuan1_1", ["linghangyuan1_1", "linghangyuan1_2", "linghangyuan2_1"], ("linghangyuan3_2", "Data Set: My Countless Selves")),
        CreateCharacter(Explorer, "Explorer", "スカベンジャー", "tansuozhe1_1", ["tansuozhe1_1", "tansuozhe1_2", "tansuozhe21_1", "tansuozhe21_2"], ("tansuozhe_2", "Closeness on a Holiday"))
    ];

    private static Character CreateCharacter(int id, string englishName, string japaneseName, string mainPaintingKey, string[] paintingKeys, (string Key, string Name) outfit) =>
        new Character
        {
            Id = id,
            EnglishName = englishName,
            JapaneseName = japaneseName,
            MainPaintingKey = mainPaintingKey,
            Paintings = paintingKeys.Select(key => new CharacterPainting { CharacterId = id, PaintingKey = key }).ToList(),
            Outfits = [new CharacterOutfit { CharacterId = id, PaintingKey = outfit.Key, EnglishName = outfit.Name }]
        };
}
