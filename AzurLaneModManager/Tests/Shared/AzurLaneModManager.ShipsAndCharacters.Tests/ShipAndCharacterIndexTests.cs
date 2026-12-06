using AzurLaneModManager.Characters;
using AzurLaneModManager.Ships;
using AzurLaneModManager.Tests.Support.ShipsAndCharacters;

namespace AzurLaneModManager.ShipsAndCharacters.Tests;

public sealed class ShipAndCharacterIndexTests
{
    private readonly ShipAndCharacterIndex _searchIndex = new ShipAndCharacterIndex(
        new ShipIndex(
        [
            new Ship { Id = 30311, EnglishName = "Takao", JapaneseName = "高雄" },
            new Ship { Id = 30701, EnglishName = "Amagi (CV)", JapaneseName = "天城(空母)" },
            new Ship { Id = 40123, EnglishName = "Z23", JapaneseName = "Z23" },
            new Ship { Id = 10501, EnglishName = "Ayanami", JapaneseName = "綾波" },
            new Ship { Id = 30501, EnglishName = "Nagato", JapaneseName = "長門" },
            new Ship { Id = 99901, JapaneseName = "大和" }
        ]),
        TestCharacters.Index);

    [Fact]
    public void SearchesTheEnglishAndTheJapaneseNames()
    {
        Assert.Equal(new[] { 30311 }, Search("takao"));
        Assert.Equal(new[] { 30311 }, Search("高雄"));
        Assert.Equal(new[] { 99901 }, Search("大和"));
        Assert.Equal(new[] { TestCharacters.Explorer }, Search("explorer"));
        Assert.Equal(new[] { TestCharacters.Explorer }, Search("スカベンジャー"));
    }

    [Fact]
    public void SearchIgnoresCaseAndWordOrder() =>
        Assert.Equal(new[] { 30701 }, Search("cv AMAGI"));

    [Fact]
    public void PutsTheShipsWhoseNameStartsWithTheSearchFirst() =>
        Assert.Equal(new[] { 30501, 10501 }, Search("na"));

    [Fact]
    public void SearchesTheShipsAndTheCharactersTogether() =>
        Assert.Equal(new[] { 30311, TestCharacters.TB, 30501 }, Search("t"));

    [Fact]
    public void AnEmptySearchFindsEveryShipAndCharacterById() =>
        Assert.Equal(new[] { 10501, 30311, 30501, 30701, 40123, 99901, TestCharacters.TB, TestCharacters.Explorer }, Search(" "));

    [Fact]
    public void NamesAShipOrACharacterByItsId()
    {
        ShipAndCharacterIndex index = TestShipsAndCharacters.Index;

        Assert.Equal("Takao", index.FindName(TestShips.Takao));
        Assert.Equal("Explorer", index.FindName(TestCharacters.Explorer));
        Assert.Null(index.FindName(1));
    }

    [Fact]
    public void FindsEveryNameOfAShipOrACharacter()
    {
        ShipAndCharacterIndex index = TestShipsAndCharacters.Index;

        ShipOrCharacterNames? takao = index.FindNames(TestShips.Takao);
        ShipOrCharacterNames? explorer = index.FindNames(TestCharacters.Explorer);

        Assert.Equal("Takao", takao?.EnglishName);
        Assert.Equal("高雄", takao?.JapaneseName);
        Assert.Equal("Explorer", explorer?.EnglishName);
        Assert.Equal("スカベンジャー", explorer?.JapaneseName);
        Assert.Null(index.FindNames(1));
    }

    [Fact]
    public void ACharacterWithoutAnEnglishNameIsNamedInJapanese()
    {
        List<Character> characters = TestCharacters.CreateCharacters();
        characters[1].EnglishName = null;
        ShipAndCharacterIndex index = new ShipAndCharacterIndex(TestShips.Index, new CharacterIndex(characters));

        Assert.Equal("スカベンジャー", index.FindName(TestCharacters.Explorer));
    }

    // The game gives ships and characters ids of their own; should data ever give one id to both, the ship is the one a mod's id names, as it was before the
    //  characters came.
    [Fact]
    public void NamesTheShipWhenAShipAndACharacterShareAnId()
    {
        Character sharedId = new Character { Id = TestShips.Takao, EnglishName = "Not Takao", MainPaintingKey = "a", Paintings = [new CharacterPainting { PaintingKey = "a" }] };
        ShipAndCharacterIndex index = new ShipAndCharacterIndex(TestShips.Index, new CharacterIndex([sharedId]));

        Assert.Equal("Takao", index.FindName(TestShips.Takao));
        Assert.Equal("Takao", index.FindNames(TestShips.Takao)?.EnglishName);
    }

    [Fact]
    public void KeepsBothIndexes()
    {
        ShipIndex ships = new ShipIndex([]);
        CharacterIndex characters = new CharacterIndex([]);

        ShipAndCharacterIndex index = new ShipAndCharacterIndex(ships, characters);

        Assert.Same(ships, index.Ships);
        Assert.Same(characters, index.Characters);
    }

    [Fact]
    public void HasShipsAndCharactersWhenBothListsHoldSome() =>
        Assert.True(new ShipAndCharacterIndex(TestShips.Index, TestCharacters.Index).HasShipsAndCharacters);

    [Fact]
    public void HasNoShipsAndCharactersWhenEitherListIsEmpty()
    {
        Assert.False(new ShipAndCharacterIndex(new ShipIndex([]), TestCharacters.Index).HasShipsAndCharacters);
        Assert.False(new ShipAndCharacterIndex(TestShips.Index, new CharacterIndex([])).HasShipsAndCharacters);
        Assert.False(new ShipAndCharacterIndex(new ShipIndex([]), new CharacterIndex([])).HasShipsAndCharacters);
    }

    private int[] Search(string text) =>
        _searchIndex.Search(text).ToArray();
}
