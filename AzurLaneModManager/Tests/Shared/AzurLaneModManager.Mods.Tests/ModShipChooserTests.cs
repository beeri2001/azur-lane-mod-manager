using AzurLaneModManager.Mods.Classification;
using AzurLaneModManager.Tests.Support;

namespace AzurLaneModManager.Mods.Tests;

public sealed class ModShipChooserTests
{
    private readonly ModShipChooser _chooser = new ModShipChooser();

    [Fact]
    public void AShipChosenForASkinReplacesItsShip() =>
        Assert.Equal([TestShips.Atago], _chooser.Choose([TestShips.Takao], TestShips.Atago, ModConstants.Categories.Skin));

    [Fact]
    public void AShipChosenForAnyOtherModIsAddedOnce()
    {
        List<int> added = _chooser.Choose([TestShips.Takao], TestShips.Atago, ModConstants.Categories.LoadingScreen);
        List<int> again = _chooser.Choose(added, TestShips.Takao, ModConstants.Categories.LoadingScreen);

        Assert.Equal([TestShips.Takao, TestShips.Atago], added);
        Assert.Equal([TestShips.Takao, TestShips.Atago], again);
    }

    [Fact]
    public void OffersTheShipsTheSearchFindsThatAreNotChosenYet()
    {
        IReadOnlyList<int> all = FindChoices("ta", [], 10);
        IReadOnlyList<int> withoutChosen = FindChoices("ta", [TestShips.Takao], 10);

        Assert.Equal([TestShips.Takao, TestShips.Taihou, TestShips.Atago], all);
        Assert.Equal([TestShips.Taihou, TestShips.Atago], withoutChosen);
    }

    [Fact]
    public void OffersNoMoreShipsThanAskedFor() =>
        Assert.Equal(2, FindChoices("a", [], 2).Count);

    [Theory]
    [InlineData("")]
    [InlineData("  ")]
    public void OffersNothingBeforeSomethingIsTyped(string text) =>
        Assert.Empty(FindChoices(text, [], 10));

    private IReadOnlyList<int> FindChoices(string text, IReadOnlyList<int> chosenShipIds, int count) =>
        _chooser.FindChoices(TestShips.Index, text, chosenShipIds, count).Select(ship => ship.Id).ToList();
}
