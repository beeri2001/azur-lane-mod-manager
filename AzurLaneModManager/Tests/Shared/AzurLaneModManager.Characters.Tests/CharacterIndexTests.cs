using AzurLaneModManager.Tests.Support.ShipsAndCharacters;


namespace AzurLaneModManager.Characters.Tests;

public sealed class CharacterIndexTests
{
    [Fact]
    public void KnowsEachCharacterByItsIdInIdOrder()
    {
        CharacterIndex index = new CharacterIndex(TestCharacters.CreateCharacters().AsEnumerable().Reverse());

        Assert.Equal([TestCharacters.TB, TestCharacters.Explorer], index.Characters.Select(character => character.Id));
        Assert.Equal("Explorer", index.FindCharacter(TestCharacters.Explorer)?.EnglishName);
        Assert.Null(index.FindCharacter(TestShips.Takao));
    }

    [Fact]
    public void NamesACharacterInEnglish()
    {
        Assert.Equal("Explorer", TestCharacters.Index.FindName(TestCharacters.Explorer));
        Assert.Null(TestCharacters.Index.FindName(1));
    }

    [Fact]
    public void ACharacterWithoutAnEnglishNameIsNamedInJapanese()
    {
        List<Character> characters = TestCharacters.CreateCharacters();
        characters[1].EnglishName = null;
        CharacterIndex index = new CharacterIndex(characters);

        Assert.Equal("スカベンジャー", index.FindName(TestCharacters.Explorer));
    }

    [Theory]
    [InlineData("tansuozhe21_2", TestCharacters.Explorer)]
    [InlineData("TANSUOZHE1_1", TestCharacters.Explorer)]
    [InlineData("linghangyuan2_1", TestCharacters.TB)]
    public void FindsACharactersPaintingByItsKey(string paintingKey, int expectedCharacterId)
    {
        CharacterPainting? painting = TestCharacters.Index.FindPainting(paintingKey);

        Assert.Equal(expectedCharacterId, painting?.CharacterId);
        Assert.Null(TestCharacters.Index.FindOutfit(paintingKey));
    }

    [Theory]
    [InlineData("tansuozhe_2", TestCharacters.Explorer)]
    [InlineData("LINGHANGYUAN3_2", TestCharacters.TB)]
    public void FindsACharactersOutfitByItsKey(string paintingKey, int expectedCharacterId)
    {
        CharacterOutfit? outfit = TestCharacters.Index.FindOutfit(paintingKey);

        Assert.Equal(expectedCharacterId, outfit?.CharacterId);
        Assert.Null(TestCharacters.Index.FindPainting(paintingKey));
    }

    [Theory]
    [InlineData("gaoxiong_4")]
    [InlineData("tansuozhe9_1")]
    public void FindsNoCharacterForAnotherKey(string paintingKey)
    {
        Assert.Null(TestCharacters.Index.FindPainting(paintingKey));
        Assert.Null(TestCharacters.Index.FindOutfit(paintingKey));
    }
}
