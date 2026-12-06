using System.Security.Cryptography;
using AzurLaneModManager.Importing.Models.Planning;
using AzurLaneModManager.Importing.Planning;
using AzurLaneModManager.Importing.Tests.Support;
using AzurLaneModManager.Mods;
using AzurLaneModManager.Mods.MetadataFiles;
using AzurLaneModManager.Tests.Support.Importing;
using AzurLaneModManager.Tests.Support.ShipsAndCharacters;

namespace AzurLaneModManager.Importing.Tests.ShipsAndCharacters;

/// <summary>
/// A skin's ship, found from its bundles' names: each bundle's base name is the painting key of one of the game's skins, and so of its ship.
/// </summary>
public sealed class ShipDetectionTests
{
    [Fact]
    public void ASkinGetsTheShipOfTheSkinItsBundlesAreNamedAfter()
    {
        using DirectoryTreeBuilder tree = new DirectoryTreeBuilder()
            .Bundle("Amagi(CV) - Throne of Fallen Petals Mod [live2d]/live2d/tiancheng_cv_2");

        ProposedMod mod = Assert.Single(Plan(tree).Mods);

        Assert.Equal([TestShips.AmagiCv], mod.ModDraft.ShipOrCharacterIds);
    }

    [Fact]
    public void TheBundlesForThePartsOfASkinGiveItsShipOnce()
    {
        using DirectoryTreeBuilder tree = new DirectoryTreeBuilder()
            .Bundle("Littorio Office Lady/painting/lituoliao_5")
            .Bundle("Littorio Office Lady/painting/lituoliao_5_n")
            .Bundle("Littorio Office Lady/painting/lituoliao_5_tex")
            .Bundle("Littorio Office Lady/paintingface/lituoliao_5")
            .Bundle("Littorio Office Lady/shipyardicon/lituoliao_5");

        ProposedMod mod = Assert.Single(Plan(tree).Mods);

        Assert.Equal([TestShips.Littorio], mod.ModDraft.ShipOrCharacterIds);
    }

    [Fact]
    public void EachSkinSplitFromADumpGetsItsOwnShip()
    {
        using DirectoryTreeBuilder tree = new DirectoryTreeBuilder()
            .Bundle("Dump/painting/gaoxiong_4")
            .Bundle("Dump/painting/aidang_4");

        IReadOnlyList<ProposedMod> mods = Plan(tree).Mods;

        Assert.Equal(["Atago - aidang_4", "Takao - gaoxiong_4"], mods.Select(mod => mod.ModDraft.Name));
        Assert.Equal([TestShips.Atago], mods[0].ModDraft.ShipOrCharacterIds);
        Assert.Equal([TestShips.Takao], mods[1].ModDraft.ShipOrCharacterIds);
    }

    // A painting of a character that is not a ship, or a skin of a ship newer than the ships, so the user checks it.
    [Fact]
    public void APaintingNoKnownSkinIsNamedAfterIsACharacterPaintingToCheck()
    {
        using DirectoryTreeBuilder tree = new DirectoryTreeBuilder()
            .Bundle("Navigator/painting/linghangyuan1_1")
            .Bundle("Navigator/painting/linghangyuan1_1_tex");

        ProposedMod mod = Assert.Single(Plan(tree).Mods);

        Assert.Equal(ModConstants.Categories.CharacterPainting, mod.ModDraft.Category);
        Assert.Equal(ModConstants.SkinSubCategories.Static, mod.ModDraft.SubCategory);
        Assert.Empty(mod.ModDraft.ShipOrCharacterIds);
        Assert.Equal([ManualReviewReason.CharacterPainting], mod.ManualReviewReasons);
    }

    [Fact]
    public void EachCharacterSplitFromADumpIsACharacterPaintingOfItsOwn()
    {
        using DirectoryTreeBuilder tree = new DirectoryTreeBuilder()
            .Bundle("Dump/painting/gaoxiong_4")
            .Bundle("Dump/painting/lingyangzhe1_1")
            .Bundle("Dump/painting/lingyangzhe1_2");

        IReadOnlyList<ProposedMod> mods = Plan(tree).Mods;

        Assert.Equal(["Takao - gaoxiong_4", "lingyangzhe1"], mods.Select(mod => mod.ModDraft.Name));
        Assert.Equal(ModConstants.Categories.Skin, mods[0].ModDraft.Category);
        Assert.Equal(ModConstants.Categories.CharacterPainting, mods[1].ModDraft.Category);
        Assert.Equal([ManualReviewReason.SplitFromDump, ManualReviewReason.CharacterPainting], mods[1].ManualReviewReasons);
    }

    [Fact]
    public void AModThatIsNoSkinGetsNoShip()
    {
        using DirectoryTreeBuilder tree = new DirectoryTreeBuilder()
            .Bundle("Takao Loading Screen/loadingbg/gaoxiong_4");

        ProposedMod mod = Assert.Single(Plan(tree).Mods);

        Assert.Equal(ModConstants.Categories.LoadingScreen, mod.ModDraft.Category);
        Assert.Empty(mod.ModDraft.ShipOrCharacterIds);
    }

    // Its metadata file decides, even when its bundles name another ship.
    [Fact]
    public async Task AModInTheSuitesOwnFormatKeepsTheShipsOfItsMetadataFile()
    {
        using DirectoryTreeBuilder tree = new DirectoryTreeBuilder()
            .Bundle("Belfast/painting/beierfasite_2");
        byte[] content = File.ReadAllBytes(tree.GetFullPath("Belfast/painting/beierfasite_2"));
        ModMetadataFile file = new ModMetadataFile
        {
            Name = "Belfast · Maid",
            Category = ModConstants.Categories.Skin,
            SubCategory = ModConstants.SkinSubCategories.Static,
            ShipOrCharacterIds = [TestShips.Takao],
            Files = [new ModMetadataFileEntry { TargetPath = "AssetBundles/painting/beierfasite_2", ContentHash = Convert.ToHexStringLower(SHA256.HashData(content)), ContentLength = content.Length }]
        };
        await new ModMetadataFileWriter().WriteAsync(tree.GetFullPath("Belfast"), file, TestContext.Current.CancellationToken);

        ProposedMod mod = Assert.Single(Plan(tree).Mods);

        Assert.Equal(ModLayout.MetadataFile, mod.Layout);
        Assert.Equal([TestShips.Takao], mod.ModDraft.ShipOrCharacterIds);
    }

    // Without the test characters, so a character's painting stands for one the data does not know.
    private static ImportPlan Plan(DirectoryTreeBuilder tree) =>
        TestImportPlanner.Create(TestShips.Index).Plan(tree.RootPath, null, TestContext.Current.CancellationToken);
}
