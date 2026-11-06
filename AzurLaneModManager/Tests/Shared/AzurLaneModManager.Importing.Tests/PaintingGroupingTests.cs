using AzurLaneModManager.Importing.Models.Planning;
using AzurLaneModManager.Importing.Planning;
using AzurLaneModManager.Importing.Tests.Support;
using AzurLaneModManager.Tests.Support;

namespace AzurLaneModManager.Importing.Tests;

/// <summary>
/// The skins a dump is split into, when the game's ships are known: a bundle belongs to the longest painting key its name starts with, a story painting to its
///  character, and any other bundle to its base name.
/// </summary>
public sealed class PaintingGroupingTests
{
    [Fact]
    public void AMergedDumpIsSplitPerKnownSkinNewSkinAndCharacter()
    {
        using DirectoryTreeBuilder tree = new DirectoryTreeBuilder()
            .Bundle("Dump/painting/gaoxiong_4")
            .Bundle("Dump/painting/gaoxiong_4_front_tex")
            .Bundle("Dump/painting/npcgaoxiong_4_n")
            .Bundle("Dump/painting/aidang_9_tex")
            .Bundle("Dump/painting/lingyangzhe1_1")
            .Bundle("Dump/painting/lingyangzhe1_2_tex");

        List<ProposedMod> mods = Plan(tree).Mods.OrderBy(mod => mod.ModDraft.Name, StringComparer.Ordinal).ToList();

        Assert.Equal(["Atago - aidang_9", "Takao - gaoxiong_4", "lingyangzhe1"], mods.Select(mod => mod.ModDraft.Name));
        Assert.Equal([1, 3, 2], mods.Select(mod => mod.Files.Count));
        Assert.Equal([TestShips.Atago], mods[0].ModDraft.ShipIds);
        Assert.Equal([TestShips.Takao], mods[1].ModDraft.ShipIds);
        Assert.Empty(mods[2].ModDraft.ShipIds);
    }

    [Fact]
    public void AStoryPaintingJoinsTheOnlySkinInItsDumpWithTheSameFirstWord()
    {
        using DirectoryTreeBuilder tree = new DirectoryTreeBuilder()
            .Bundle("Dump/painting/tiancheng_cv_2")
            .Bundle("Dump/painting/tiancheng_pt_tex")
            .Bundle("Dump/painting/aidang_4_tex");

        List<ProposedMod> mods = Plan(tree).Mods.OrderBy(mod => mod.ModDraft.Name).ToList();

        Assert.Equal(["Amagi(CV) - tiancheng_cv_2", "Atago - aidang_4"], mods.Select(mod => mod.ModDraft.Name));
        Assert.Equal(2, mods[0].Files.Count);
        Assert.Equal([TestShips.AmagiCv], mods[0].ModDraft.ShipIds);
    }

    [Fact]
    public void BundlesThatAreNoSkinKeepTheirBaseNames()
    {
        using DirectoryTreeBuilder tree = new DirectoryTreeBuilder()
            .Bundle("loadingbg/bg_10")
            .Bundle("loadingbg/bg_4")
            .Bundle("painting/lingyangzhe1_1");

        List<ProposedMod> mods = Plan(tree).Mods.OrderBy(mod => mod.ModDraft.Name).ToList();

        Assert.Equal(["bg_10", "bg_4", "lingyangzhe1"], mods.Select(mod => mod.ModDraft.Name));
    }

    [Fact]
    public void ADirectoryWhoseBundlesAreOneSkinWithItsPartsIsOneMod()
    {
        using DirectoryTreeBuilder tree = new DirectoryTreeBuilder()
            .Bundle("Takao Bunny/painting/gaoxiong_4")
            .Bundle("Takao Bunny/painting/gaoxiong_4_wjz")
            .Bundle("Takao Bunny/painting/npcgaoxiong_4");

        ProposedMod mod = Assert.Single(Plan(tree).Mods);

        Assert.Equal("Takao Bunny", mod.ModDraft.Name);
        Assert.Equal(ModLayout.ModDirectory, mod.Layout);
        Assert.Equal([TestShips.Takao], mod.ModDraft.ShipIds);
    }

    // Some parts have no "_" before their ending ("dafeng_5f1_tex"); they were split off as the ship's default skin.
    [Fact]
    public void APartWhoseEndingFollowsTheSkinNumberDirectlyStaysInItsMod()
    {
        using DirectoryTreeBuilder tree = new DirectoryTreeBuilder()
            .Bundle("Takao Bunny/painting/gaoxiong_4")
            .Bundle("Takao Bunny/painting/gaoxiong_4f1_tex")
            .Bundle("Takao Bunny/painting/gaoxiong_4bg_tex");

        ProposedMod mod = Assert.Single(Plan(tree).Mods);

        Assert.Equal("Takao Bunny", mod.ModDraft.Name);
        Assert.Equal(ModLayout.ModDirectory, mod.Layout);
        Assert.Equal(3, mod.Files.Count);
        Assert.Equal([TestShips.Takao], mod.ModDraft.ShipIds);
    }

    [Fact]
    public void APartWhoseEndingFollowsTheNumberOfANewSkinIsThatSkins()
    {
        using DirectoryTreeBuilder tree = new DirectoryTreeBuilder()
            .Bundle("Dump/painting/aidang_9")
            .Bundle("Dump/painting/aidang_9bg_tex")
            .Bundle("Dump/painting/gaoxiong_4f1_tex");

        List<ProposedMod> mods = Plan(tree).Mods.OrderBy(mod => mod.ModDraft.Name).ToList();

        Assert.Equal(["Atago - aidang_9", "Takao - gaoxiong_4"], mods.Select(mod => mod.ModDraft.Name));
        Assert.Equal([2, 1], mods.Select(mod => mod.Files.Count));
    }

    // The game lists "_asmr" as a skin with a painting key of its own, but its files go with the skin they extend.
    [Fact]
    public void AnAsmrBundleOfAKnownKeyStaysInTheModOfItsSkin()
    {
        using DirectoryTreeBuilder tree = new DirectoryTreeBuilder()
            .Bundle("Takao Bunny/painting/gaoxiong_4_tex")
            .Bundle("Takao Bunny/spinepainting/gaoxiong_4_asmr")
            .Bundle("Takao Bunny/spinepainting/gaoxiong_4_asmr_res");

        ProposedMod mod = Assert.Single(Plan(tree).Mods);

        Assert.Equal("Takao Bunny", mod.ModDraft.Name);
        Assert.Equal(ModLayout.ModDirectory, mod.Layout);
        Assert.Equal(3, mod.Files.Count);
        Assert.Equal([TestShips.Takao], mod.ModDraft.ShipIds);
    }

    [Fact]
    public void AnAsmrBundleInADumpGoesToTheModOfItsSkin()
    {
        using DirectoryTreeBuilder tree = new DirectoryTreeBuilder()
            .Bundle("Dump/painting/gaoxiong_4_tex")
            .Bundle("Dump/spinepainting/gaoxiong_4_asmr_res")
            .Bundle("Dump/painting/aidang_4_tex");

        List<ProposedMod> mods = Plan(tree).Mods.OrderBy(mod => mod.ModDraft.Name).ToList();

        Assert.Equal(["Atago - aidang_4", "Takao - gaoxiong_4"], mods.Select(mod => mod.ModDraft.Name));
        Assert.Equal([1, 2], mods.Select(mod => mod.Files.Count));
    }

    private static ImportPlan Plan(DirectoryTreeBuilder tree) =>
        new ImportPlanner().Plan(tree.RootPath, TestShips.Index, null, TestContext.Current.CancellationToken);
}
