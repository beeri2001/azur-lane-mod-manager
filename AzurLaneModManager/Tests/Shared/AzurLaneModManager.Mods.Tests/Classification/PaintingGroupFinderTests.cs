using AzurLaneModManager.AzurLaneFiles;
using AzurLaneModManager.Mods.Classification;
using AzurLaneModManager.Ships.Skins;
using AzurLaneModManager.Ships;
using AzurLaneModManager.Tests.Support.ShipsAndCharacters;
using AzurLaneModManager.ShipsAndCharacters;

namespace AzurLaneModManager.Mods.Tests.Classification;

public sealed class PaintingGroupFinderTests
{
    private readonly PaintingGroupFinder _finder = CreateFinder(TestShipsAndCharacters.CreateService());

    [Theory]
    [InlineData("lituoliao_5_tex", "lituoliao_5", TestShips.Littorio)]
    [InlineData("GaoXiong_4_n", "gaoxiong_4", TestShips.Takao)]
    [InlineData("gaoxiong_4_front_tex", "gaoxiong_4", TestShips.Takao)]
    [InlineData("tiancheng_cv_2_wjz", "tiancheng_cv_2", TestShips.AmagiCv)]
    [InlineData("gaoxiong_4_1", "gaoxiong_4", TestShips.Takao)]
    public void ABundleBelongsToTheLongestKnownPaintingKeyItsNameStartsWith(string bundleName, string expectedKey, int expectedShipId)
    {
        PaintingGroup group = _finder.Find(bundleName);

        Assert.Equal(expectedKey, group.Key);
        Assert.Equal(expectedShipId, group.ShipId);
    }

    [Theory]
    [InlineData("gaoxiong_9_tex", "gaoxiong_9")]
    [InlineData("gaoxiong_9_front", "gaoxiong_9")]
    public void ANumberAfterAShipsDefaultKeyIsANewSkinOfThatShip(string bundleName, string expectedKey)
    {
        PaintingGroup group = _finder.Find(bundleName);

        Assert.Equal(expectedKey, group.Key);
        Assert.Equal(TestShips.Takao, group.ShipId);
    }

    [Fact]
    public void AStoryVersionOfASkinBelongsToThatSkin()
    {
        PaintingGroup group = _finder.Find("npcgaoxiong_4_tex");

        Assert.Equal("gaoxiong_4", group.Key);
        Assert.Equal(TestShips.Takao, group.ShipId);
    }

    [Theory]
    [InlineData("lingyangzhe1_2_tex", "lingyangzhe1")]
    [InlineData("shiyan_1", "shiyan")]
    [InlineData("unknownship", "unknownship")]
    public void ABundleNoKnownKeyStartsBelongsToItsCharacterWithoutAShip(string bundleName, string expectedKey)
    {
        PaintingGroup group = _finder.Find(bundleName);

        Assert.Equal(expectedKey, group.Key);
        Assert.Null(group.ShipId);
    }

    [Fact]
    public void WithoutShipsABundleBelongsToItsBaseName()
    {
        PaintingGroup group = CreateFinder(TestShipsAndCharacters.CreateService(new ShipIndex([]))).Find("gaoxiong_4_tex");

        Assert.Equal("gaoxiong_4", group.Key);
        Assert.Null(group.ShipId);
    }

    [Fact]
    public void AnUnknownBundleJoinsTheOnlySkinNextToItWithTheSameFirstWord()
    {
        IReadOnlyDictionary<string, PaintingGroup> groups = _finder.FindGroups(["tiancheng_cv_2", "tiancheng_pt"]);

        Assert.Equal("tiancheng_cv_2", groups["tiancheng_pt"].Key);
        Assert.Equal(TestShips.AmagiCv, groups["tiancheng_pt"].ShipId);
    }

    [Fact]
    public void AnUnknownBundleNextToTwoSkinsWithTheSameFirstWordStaysOnItsOwn()
    {
        IReadOnlyDictionary<string, PaintingGroup> groups = _finder.FindGroups(["tiancheng_cv", "tiancheng_cv_2", "tiancheng_pt"]);

        Assert.Equal("tiancheng_pt", groups["tiancheng_pt"].Key);
        Assert.Null(groups["tiancheng_pt"].ShipId);
    }

    [Fact]
    public void AnUnknownBundleWithAnotherFirstWordStaysOnItsOwn()
    {
        IReadOnlyDictionary<string, PaintingGroup> groups = _finder.FindGroups(["gaoxiong_4", "lingyangzhe1_1"]);

        Assert.Equal("lingyangzhe1", groups["lingyangzhe1_1"].Key);
        Assert.Null(groups["lingyangzhe1_1"].ShipId);
    }

    [Theory]
    [InlineData("gaoxiong_3_tex", "gaoxiong_4")]
    [InlineData("gaoxiong_4", "gaoxiong_4")]
    [InlineData("gaoxiong_3_rw_tex", "gaoxiong_4")]
    [InlineData("gaoxiong_5", "gaoxiong_5")]
    [InlineData("gaoxiong_6", "gaoxiong_6")]
    [InlineData("aidang_2", "aidang_2")]
    public void TwoKeysTheGameLinksAreOneSkinUnderItsMainKey(string bundleName, string expectedKey)
    {
        ShipIndex ships = new ShipIndex(
        [
            new Ship
            {
                Id = TestShips.Takao,
                Skins =
                [
                    new ShipSkin { Id = 1, ShipId = TestShips.Takao, PaintingKey = "gaoxiong_3", Kind = ShipSkinKind.Skin, EnglishName = "One Name", MainPaintingKey = "gaoxiong_4" },
                    new ShipSkin { Id = 2, ShipId = TestShips.Takao, PaintingKey = "gaoxiong_4", Kind = ShipSkinKind.Skin, EnglishName = "One Name" },
                    new ShipSkin { Id = 3, ShipId = TestShips.Takao, PaintingKey = "gaoxiong_5", Kind = ShipSkinKind.Skin, EnglishName = "Another Name" },
                    new ShipSkin { Id = 4, ShipId = TestShips.Takao, PaintingKey = "gaoxiong_6", Kind = ShipSkinKind.Skin, EnglishName = "Another Name" }
                ]
            },
            new Ship
            {
                Id = TestShips.Atago,
                Skins = [new ShipSkin { Id = 5, ShipId = TestShips.Atago, PaintingKey = "aidang_2", Kind = ShipSkinKind.Skin, EnglishName = "One Name" }]
            }
        ]);

        PaintingGroup group = CreateFinder(TestShipsAndCharacters.CreateService(ships)).Find(bundleName);

        Assert.Equal(expectedKey, group.Key);
    }

    private static PaintingGroupFinder CreateFinder(ShipAndCharacterService shipAndCharacterService) =>
        new PaintingGroupFinder(new BundleNameParser(), shipAndCharacterService);
}
