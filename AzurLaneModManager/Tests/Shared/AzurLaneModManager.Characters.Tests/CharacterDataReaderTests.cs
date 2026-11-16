using System.Text;
using AzurLaneModManager.Characters.Fetching;
using AzurLaneModManager.FetchableResources.Reading;

namespace AzurLaneModManager.Characters.Tests;

public sealed class CharacterDataReaderTests
{
    private const string Explorer = """
        {
          "format": 1,
          "version": "2026-11-15",
          "characters": [
            {
              "id": 990003,
              "englishName": "Explorer",
              "japaneseName": "スカベンジャー",
              "mainPaintingKey": "tansuozhe1_1",
              "paintings": [ { "paintingKey": "tansuozhe1_1" }, { "paintingKey": "tansuozhe21_2" } ],
              "outfits": [ { "paintingKey": "tansuozhe_2", "englishName": "Closeness on a Holiday", "japaneseName": "休日の寄り添い" } ]
            }
          ]
        }
        """;

    [Fact]
    public async Task ReadsTheVersionAndEachCharacterWithItsNamesMainPaintingPaintingsAndOutfits()
    {
        CharacterData data = await ReadAsync(Explorer);

        Assert.Equal("2026-11-15", data.Version);
        Character explorer = Assert.Single(data.Characters);
        Assert.Equal(990003, explorer.Id);
        Assert.Equal("Explorer", explorer.EnglishName);
        Assert.Equal("スカベンジャー", explorer.JapaneseName);
        Assert.Equal("tansuozhe1_1", explorer.MainPaintingKey);
        Assert.Equal(["tansuozhe1_1", "tansuozhe21_2"], explorer.Paintings.Select(painting => painting.PaintingKey));
        CharacterOutfit outfit = Assert.Single(explorer.Outfits);
        Assert.Equal("tansuozhe_2", outfit.PaintingKey);
        Assert.Equal("Closeness on a Holiday", outfit.EnglishName);
        Assert.Equal("休日の寄り添い", outfit.JapaneseName);
    }

    [Fact]
    public async Task GivesEachPaintingAndOutfitItsCharactersId()
    {
        CharacterData data = await ReadAsync(Explorer);

        Character explorer = data.Characters[0];
        Assert.All(explorer.Paintings, painting => Assert.Equal(990003, painting.CharacterId));
        Assert.All(explorer.Outfits, outfit => Assert.Equal(990003, outfit.CharacterId));
    }

    [Fact]
    public async Task ACharacterNeedsNoNamesAndNoOutfits()
    {
        const string json = """{ "version": "1", "characters": [ { "id": 990003, "mainPaintingKey": "a", "paintings": [ { "paintingKey": "a" } ] } ] }""";

        CharacterData data = await ReadAsync(json);

        Character character = Assert.Single(data.Characters);
        Assert.Null(character.EnglishName);
        Assert.Null(character.JapaneseName);
        Assert.Empty(character.Outfits);
    }

    [Fact]
    public async Task RefusesAFileOfANewerFormatAsTooNewEvenWhenItsShapeHasChanged()
    {
        int newerFormat = CharacterDataReader.HighestFormat + 1;
        string json = $$"""{ "format": {{newerFormat}}, "release": "1", "people": [] }""";

        Exception? exception = await Record.ExceptionAsync(() => ReadAsync(json));

        FetchableResourceFormatTooNewException tooNew = Assert.IsType<FetchableResourceFormatTooNewException>(exception);
        Assert.Equal(newerFormat, tooNew.Format);
    }

    [Theory]
    // Not character data at all, a format that is no whole number from 1, or no version or characters.
    [InlineData("""[]""")]
    [InlineData("""{ "format": "1", "version": "1", "characters": [] }""")]
    [InlineData("""{ "format": 0, "version": "1", "characters": [] }""")]
    [InlineData("""{ "version": "", "characters": [] }""")]
    [InlineData("""{ "characters": [] }""")]
    [InlineData("""{ "version": "1" }""")]
    [InlineData("""{ "version": "1", "characters": null }""")]
    // A character, or a character's paintings or outfits, that are null.
    [InlineData("""{ "version": "1", "characters": [ null ] }""")]
    [InlineData("""{ "version": "1", "characters": [ { "id": 1, "mainPaintingKey": "a", "paintings": null } ] }""")]
    [InlineData("""{ "version": "1", "characters": [ { "id": 1, "mainPaintingKey": "a", "paintings": [ null ] } ] }""")]
    [InlineData("""{ "version": "1", "characters": [ { "id": 1, "mainPaintingKey": "a", "paintings": [ { "paintingKey": "a" } ], "outfits": null } ] }""")]
    [InlineData("""{ "version": "1", "characters": [ { "id": 1, "mainPaintingKey": "a", "paintings": [ { "paintingKey": "a" } ], "outfits": [ null ] } ] }""")]
    // A character without an id, paintings or main painting, or with a main painting that is none of its paintings.
    [InlineData("""{ "version": "1", "characters": [ { "mainPaintingKey": "a", "paintings": [ { "paintingKey": "a" } ] } ] }""")]
    [InlineData("""{ "version": "1", "characters": [ { "id": 1, "mainPaintingKey": "a" } ] }""")]
    [InlineData("""{ "version": "1", "characters": [ { "id": 1, "mainPaintingKey": "a", "paintings": [] } ] }""")]
    [InlineData("""{ "version": "1", "characters": [ { "id": 1, "paintings": [ { "paintingKey": "a" } ] } ] }""")]
    [InlineData("""{ "version": "1", "characters": [ { "id": 1, "mainPaintingKey": "b", "paintings": [ { "paintingKey": "a" } ] } ] }""")]
    // A painting or outfit without a painting key.
    [InlineData("""{ "version": "1", "characters": [ { "id": 1, "mainPaintingKey": "a", "paintings": [ { "paintingKey": "a" }, { } ] } ] }""")]
    [InlineData("""{ "version": "1", "characters": [ { "id": 1, "mainPaintingKey": "a", "paintings": [ { "paintingKey": "a" } ], "outfits": [ { "englishName": "b" } ] } ] }""")]
    // Two characters of one id.
    [InlineData("""{ "version": "1", "characters": [ { "id": 1, "mainPaintingKey": "a", "paintings": [ { "paintingKey": "a" } ] }, { "id": 1, "mainPaintingKey": "b", "paintings": [ { "paintingKey": "b" } ] } ] }""")]
    // A painting key twice: another painting's of the same or another character, or an outfit's.
    [InlineData("""{ "version": "1", "characters": [ { "id": 1, "mainPaintingKey": "a", "paintings": [ { "paintingKey": "a" }, { "paintingKey": "a" } ] } ] }""")]
    [InlineData("""{ "version": "1", "characters": [ { "id": 1, "mainPaintingKey": "a", "paintings": [ { "paintingKey": "a" } ] }, { "id": 2, "mainPaintingKey": "a", "paintings": [ { "paintingKey": "a" } ] } ] }""")]
    [InlineData("""{ "version": "1", "characters": [ { "id": 1, "mainPaintingKey": "a", "paintings": [ { "paintingKey": "a" } ], "outfits": [ { "paintingKey": "a" } ] } ] }""")]
    public async Task RefusesWhatIsNotCharacterData(string json)
    {
        Exception? exception = await Record.ExceptionAsync(() => ReadAsync(json));

        Assert.IsType<InvalidDataException>(exception);
    }

    [Fact]
    public async Task ComparesPaintingKeysIgnoringLetterCase()
    {
        const string json = """{ "version": "1", "characters": [ { "id": 1, "mainPaintingKey": "a", "paintings": [ { "paintingKey": "a" } ], "outfits": [ { "paintingKey": "A" } ] } ] }""";

        Exception? exception = await Record.ExceptionAsync(() => ReadAsync(json));

        Assert.IsType<InvalidDataException>(exception);
    }

    private static async Task<CharacterData> ReadAsync(string json)
    {
        using MemoryStream stream = new MemoryStream(Encoding.UTF8.GetBytes(json));

        return await new CharacterDataReader().ReadAsync(stream, TestContext.Current.CancellationToken);
    }
}
