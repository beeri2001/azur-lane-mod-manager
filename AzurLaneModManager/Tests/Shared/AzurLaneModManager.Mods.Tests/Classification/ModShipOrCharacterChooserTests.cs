using AzurLaneModManager.Mods.Classification;
using AzurLaneModManager.Tests.Support.ShipsAndCharacters;

namespace AzurLaneModManager.Mods.Tests.Classification;

public sealed class ModShipOrCharacterChooserTests
{
    private readonly ModShipOrCharacterChooser _chooser = new ModShipOrCharacterChooser(TestShipsAndCharacters.CreateService());

    [Fact]
    public void AShipChosenForASkinReplacesItsShip() =>
        Assert.Equal([TestShips.Atago], _chooser.Choose([TestShips.Takao], TestShips.Atago, ModConstants.Categories.Skin));

    [Fact]
    public void AChoiceForACharacterPaintingReplacesItsCharacter() =>
        Assert.Equal([TestCharacters.Explorer], _chooser.Choose([TestCharacters.TB], TestCharacters.Explorer, ModConstants.Categories.CharacterPainting));

    [Fact]
    public void AShipChosenForAnyOtherModIsAddedOnce()
    {
        List<int> added = _chooser.Choose([TestShips.Takao], TestShips.Atago, ModConstants.Categories.LoadingScreen);
        List<int> again = _chooser.Choose(added, TestShips.Takao, ModConstants.Categories.LoadingScreen);

        Assert.Equal([TestShips.Takao, TestShips.Atago], added);
        Assert.Equal([TestShips.Takao, TestShips.Atago], again);
    }

    [Fact]
    public void ACharacterChosenForAnyOtherModIsAdded() =>
        Assert.Equal([TestShips.Takao, TestCharacters.TB], _chooser.Choose([TestShips.Takao], TestCharacters.TB, ModConstants.Categories.LoadingScreen));

    [Theory]
    [InlineData(ModConstants.Categories.Skin, true)]
    [InlineData(ModConstants.Categories.CharacterPainting, true)]
    [InlineData(ModConstants.Categories.LoadingScreen, false)]
    [InlineData(ModConstants.Categories.LoginScreen, false)]
    public void OnlyASkinAndACharacterPaintingHoldOne(string category, bool holdsOne) =>
        Assert.Equal(holdsOne, _chooser.HoldsOne(category));

    [Fact]
    public void OffersTheShipsTheSearchFindsThatAreNotChosenYet()
    {
        IReadOnlyList<int> all = FindChoices("ta", [], ModConstants.Categories.LoadingScreen, 10);
        IReadOnlyList<int> withoutChosen = FindChoices("ta", [TestShips.Takao], ModConstants.Categories.LoadingScreen, 10);

        Assert.Equal([TestShips.Takao, TestShips.Taihou, TestShips.Atago], all);
        Assert.Equal([TestShips.Taihou, TestShips.Atago], withoutChosen);
    }

    [Theory]
    [InlineData(ModConstants.Categories.CharacterPainting)]
    [InlineData(ModConstants.Categories.LoadingScreen)]
    public void OffersTheCharactersToAnyModButASkin(string category) =>
        Assert.Equal([TestCharacters.Explorer], FindChoices("explorer", [], category, 10));

    [Fact]
    public void OffersOnlyShipsToASkin()
    {
        Assert.Empty(FindChoices("explorer", [], ModConstants.Categories.Skin, 10));
        Assert.Equal([TestShips.Takao], FindChoices("takao", [], ModConstants.Categories.Skin, 10));
    }

    [Fact]
    public void OffersNoMoreThanAskedFor() =>
        Assert.Equal(2, FindChoices("a", [], ModConstants.Categories.LoadingScreen, 2).Count);

    [Theory]
    [InlineData("")]
    [InlineData("  ")]
    public void OffersNothingBeforeSomethingIsTyped(string text) =>
        Assert.Empty(FindChoices(text, [], ModConstants.Categories.LoadingScreen, 10));

    private IReadOnlyList<int> FindChoices(string text, IReadOnlyList<int> chosenIds, string category, int count) =>
        _chooser.FindChoices(text, chosenIds, category, count);
}
