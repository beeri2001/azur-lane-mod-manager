using AzurLaneModManager.AzurLaneFiles;
using AzurLaneModManager.Mods;
using AzurLaneModManager.Tests.Support;

namespace AzurLaneModManager.Mods.Tests;

public sealed class SkinShipFinderTests
{
    private readonly SkinShipFinder _finder = new SkinShipFinder(new PaintingGroupFinder(new BundleNameParser()));

    [Fact]
    public void TheBundlesForThePartsOfASkinGiveItsShipOnce()
    {
        List<int> shipIds = _finder.FindShipIds(["lituoliao_5", "lituoliao_5_n", "lituoliao_5_tex"], TestShips.Index);

        Assert.Equal([TestShips.Littorio], shipIds);
    }

    [Fact]
    public void BundlesNoSkinKnowsDoNotCount()
    {
        List<int> shipIds = _finder.FindShipIds(["gaoxiong_4", "gaoxiong_99"], TestShips.Index);

        Assert.Equal([TestShips.Takao], shipIds);
    }

    [Fact]
    public void BundlesOfTwoShipsGiveNoShip()
    {
        List<int> shipIds = _finder.FindShipIds(["gaoxiong_4", "aidang_4"], TestShips.Index);

        Assert.Empty(shipIds);
    }

    [Fact]
    public void BundlesNoSkinKnowsGiveNoShip()
    {
        List<int> shipIds = _finder.FindShipIds(["unknownship_1"], TestShips.Index);

        Assert.Empty(shipIds);
    }
}
