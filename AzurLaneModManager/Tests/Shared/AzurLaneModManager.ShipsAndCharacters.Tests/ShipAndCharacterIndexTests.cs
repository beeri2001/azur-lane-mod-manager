using AzurLaneModManager.Characters;
using AzurLaneModManager.Ships;
using AzurLaneModManager.Tests.Support;

namespace AzurLaneModManager.ShipsAndCharacters.Tests;

public sealed class ShipAndCharacterIndexTests
{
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
}
