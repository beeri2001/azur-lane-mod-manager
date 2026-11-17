using AzurLaneModManager.AzurLaneFiles;
using AzurLaneModManager.Mods.Classification;
using AzurLaneModManager.Ships.Skins;
using AzurLaneModManager.Ships;
using AzurLaneModManager.ShipsAndCharacters;
using AzurLaneModManager.Tests.Support.ShipsAndCharacters;

namespace AzurLaneModManager.Mods.Tests.Classification;

public sealed class CharacterPaintingTests
{
    private readonly ShipAndCharacterService _shipAndCharacterService = TestShipsAndCharacters.CreateService();
    private readonly PaintingGroupFinder _finder;

    public CharacterPaintingTests()
    {
        _finder = new PaintingGroupFinder(new BundleNameParser(), _shipAndCharacterService);
    }

    // Every painting of a character is one group, under its main painting's key.
    [Theory]
    [InlineData("tansuozhe1_1")]
    [InlineData("tansuozhe1_1_tex")]
    [InlineData("tansuozhe21_2_tex")]
    [InlineData("TansuoZhe1_2")]
    public void AnyPaintingOfACharacterBelongsToItsMainPainting(string bundleName)
    {
        PaintingGroup group = _finder.Find(bundleName);

        Assert.Equal("tansuozhe1_1", group.Key);
        Assert.Equal(TestCharacters.Explorer, group.CharacterId);
        Assert.Null(group.ShipId);
    }

    // An outfit is sold as a skin is, so it is a group of its own.
    [Theory]
    [InlineData("tansuozhe_2")]
    [InlineData("tansuozhe_2_n_rw_tex")]
    [InlineData("tansuozhe_2_res")]
    [InlineData("npctansuozhe_2")]
    public void AnOutfitOfACharacterIsAGroupOfItsOwn(string bundleName)
    {
        PaintingGroup group = _finder.Find(bundleName);

        Assert.Equal("tansuozhe_2", group.Key);
        Assert.Equal(TestCharacters.Explorer, group.CharacterId);
        Assert.Null(group.ShipId);
    }

    [Fact]
    public void AShipsSkinHasNoCharacter()
    {
        PaintingGroup group = _finder.Find("gaoxiong_4_tex");

        Assert.Equal(TestShips.Takao, group.ShipId);
        Assert.Null(group.CharacterId);
    }

    // A stage the data does not list is a character's painting, as before.
    [Fact]
    public void APaintingNoCharacterHasStaysACharacterPaintingOfItsOwn()
    {
        PaintingGroup group = _finder.Find("tansuozhe21_3_tex");

        Assert.Equal("tansuozhe21", group.Key);
        Assert.Null(group.CharacterId);
        Assert.Null(group.ShipId);
    }

    // A painting without a ship joins the only skin whose key starts with the same word, but a character's painting has a group of its own.
    [Fact]
    public void ACharactersPaintingDoesNotJoinASkinOfTheSameFirstWord()
    {
        Ship ship = new Ship
        {
            Id = 1,
            EnglishName = "Some Ship",
            Skins = [new ShipSkin { Id = 10, ShipId = 1, PaintingKey = "tansuozhe_ship", Kind = ShipSkinKind.Default }]
        };
        PaintingGroupFinder finder = new PaintingGroupFinder(new BundleNameParser(), TestShipsAndCharacters.CreateService(new ShipIndex([ship]), TestCharacters.Index));

        IReadOnlyDictionary<string, PaintingGroup> groups = finder.FindGroups(["tansuozhe_ship", "tansuozhe_2_tex", "tansuozhe1_2_tex"]);

        Assert.Equal("tansuozhe_ship", groups["tansuozhe_ship"].Key);
        Assert.Equal("tansuozhe_2", groups["tansuozhe_2_tex"].Key);
        Assert.Equal(TestCharacters.Explorer, groups["tansuozhe_2_tex"].CharacterId);
        Assert.Equal("tansuozhe1_1", groups["tansuozhe1_2_tex"].Key);
    }

    [Fact]
    public void FindsTheCharacterOfPaintingsOfOneCharacter()
    {
        ShipOrCharacterFinder finder = new ShipOrCharacterFinder(_finder, _shipAndCharacterService);

        List<int> characterIds = finder.FindCharacterIds(["tansuozhe1_1_tex", "tansuozhe21_2", "tansuozhe_2_tex", "some_other_file"]);

        Assert.Equal([TestCharacters.Explorer], characterIds);
    }

    [Theory]
    [InlineData("tansuozhe1_1_tex", "linghangyuan1_1_tex")]
    [InlineData("some_file", "some_other_file")]
    public void FindsNoCharacterForPaintingsOfTwoOrNone(string firstBundleName, string secondBundleName)
    {
        ShipOrCharacterFinder finder = new ShipOrCharacterFinder(_finder, _shipAndCharacterService);

        List<int> characterIds = finder.FindCharacterIds([firstBundleName, secondBundleName]);

        Assert.Empty(characterIds);
    }

    [Theory]
    [InlineData("explorer")]
    [InlineData("スカベンジャー")]
    public void SearchFindsAModByItsCharactersName(string query)
    {
        ModSearch modSearch = new ModSearch(_shipAndCharacterService);
        Mod mod = new Mod
        {
            Name = "Project Identity",
            ShipOrCharacterIds = [TestCharacters.Explorer],
            Category = ModConstants.Categories.CharacterPainting,
            Files = []
        };

        string searchText = modSearch.BuildSearchText(mod);

        Assert.True(modSearch.Matches(searchText, query));
    }
}
