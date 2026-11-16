using AzurLaneModManager.AzurLaneFiles;
using AzurLaneModManager.Mods.Classification;
using AzurLaneModManager.Ships;
using AzurLaneModManager.Tests.Support.ShipsAndCharacters;

namespace AzurLaneModManager.Mods.Tests.Classification;

public sealed class ShipOrCharacterFinderTests
{
    private readonly ShipOrCharacterFinder _finder = new ShipOrCharacterFinder(new PaintingGroupFinder(new BundleNameParser()));

    [Fact]
    public void TheBundlesForThePartsOfASkinGiveItsShipOnce()
    {
        List<int> shipIds = _finder.FindShipIds(["lituoliao_5", "lituoliao_5_n", "lituoliao_5_tex"], TestShipsAndCharacters.Index);

        Assert.Equal([TestShips.Littorio], shipIds);
    }

    [Fact]
    public void BundlesNoSkinKnowsDoNotCount()
    {
        List<int> shipIds = _finder.FindShipIds(["gaoxiong_4", "gaoxiong_99"], TestShipsAndCharacters.Index);

        Assert.Equal([TestShips.Takao], shipIds);
    }

    [Fact]
    public void BundlesOfTwoShipsGiveNoShip()
    {
        List<int> shipIds = _finder.FindShipIds(["gaoxiong_4", "aidang_4"], TestShipsAndCharacters.Index);

        Assert.Empty(shipIds);
    }

    [Fact]
    public void BundlesNoSkinKnowsGiveNoShip()
    {
        List<int> shipIds = _finder.FindShipIds(["unknownship_1"], TestShipsAndCharacters.Index);

        Assert.Empty(shipIds);
    }

    [Theory]
    [InlineData(true, "lingyangzhe1_1")]
    [InlineData(true, "lingyangzhe1_1", "lingyangzhe1_1_tex")]
    [InlineData(false, "gaoxiong_4")]
    [InlineData(false, "gaoxiong_4", "lingyangzhe1_1")]
    [InlineData(false, "gaoxiong_4", "aidang_4")]
    public void BundlesNoneOfWhichBelongsToAKnownSkinNameNoSkin(bool expected, params string[] bundleNames)
    {
        bool namesNoSkin = _finder.NamesNoKnownSkin(bundleNames, TestShipsAndCharacters.Index);

        Assert.Equal(expected, namesNoSkin);
    }

    // Without the ships, no skin is known, and an unknown name says nothing.
    [Fact]
    public void WithoutShipsBundlesDoNotNameNoSkin()
    {
        bool namesNoSkin = _finder.NamesNoKnownSkin(["lingyangzhe1_1"], TestShipsAndCharacters.WithShips(new ShipIndex([])));

        Assert.False(namesNoSkin);
    }
}
