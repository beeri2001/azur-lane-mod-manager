using AzurLaneModManager.Importing.Models.Planning;
using AzurLaneModManager.Importing.Planning;
using AzurLaneModManager.Importing.Tests.Support;
using AzurLaneModManager.Tests.Support.Importing;

namespace AzurLaneModManager.Importing.Tests.Layouts;

/// <summary>
/// A copy of the game's own AssetBundles directory, such as the files from Android the desktop app downloads, is a dump already with one skin: its directory's name
///  names no mod, so its skin is named after what its bundles say and the user checks it, as for any dump (user, 2026-11-30).
/// </summary>
public sealed class GameDirectoryCopyTests
{
    [Fact]
    public void ASingleSkinInACopyOfTheGamesDirectoryIsSplitAsADump()
    {
        using DirectoryTreeBuilder tree = new DirectoryTreeBuilder()
            .Bundle("AssetBundles/painting/weikesibao_2")
            .Bundle("AssetBundles/painting/weikesibao_2_tex");

        ProposedMod mod = Assert.Single(Plan(tree.RootPath).Mods);

        Assert.Equal("Vicksburg - Dazzling Diva of the Raceway", mod.ModDraft.Name);
        Assert.Equal([ManualReviewReason.SplitFromDump], mod.ManualReviewReasons);
    }

    // The desktop app points the import at the AssetBundles directory itself.
    [Fact]
    public void TheSameWhenTheImportIsPointedAtTheCopyItself()
    {
        using DirectoryTreeBuilder tree = new DirectoryTreeBuilder()
            .Bundle("AssetBundles/painting/weikesibao_2")
            .Bundle("AssetBundles/painting/weikesibao_2_tex");

        ProposedMod mod = Assert.Single(Plan(tree.GetFullPath("AssetBundles")).Mods);

        Assert.Equal("Vicksburg - Dazzling Diva of the Raceway", mod.ModDraft.Name);
        Assert.Equal([ManualReviewReason.SplitFromDump], mod.ManualReviewReasons);
    }

    [Fact]
    public void TheDirectorysNameIsRecognizedWhateverItsLetterCase()
    {
        using DirectoryTreeBuilder tree = new DirectoryTreeBuilder()
            .Bundle("assetbundles/painting/weikesibao_2_tex");

        ProposedMod mod = Assert.Single(Plan(tree.RootPath).Mods);

        Assert.Equal("Vicksburg - Dazzling Diva of the Raceway", mod.ModDraft.Name);
    }

    // What is no ship's skin keeps its code, as a loose bundle does.
    [Fact]
    public void ALoadingScreenInACopyOfTheGamesDirectoryIsNamedAfterItsCode()
    {
        using DirectoryTreeBuilder tree = new DirectoryTreeBuilder()
            .Bundle("AssetBundles/loadingbg/bg_10");

        ProposedMod mod = Assert.Single(Plan(tree.RootPath).Mods);

        Assert.Equal("bg_10", mod.ModDraft.Name);
        Assert.Equal([ManualReviewReason.SplitFromDump], mod.ManualReviewReasons);
    }

    [Fact]
    public void TwoSkinsInACopyOfTheGamesDirectoryAreSplitAsADump()
    {
        using DirectoryTreeBuilder tree = new DirectoryTreeBuilder()
            .Bundle("AssetBundles/painting/weikesibao_tex")
            .Bundle("AssetBundles/painting/weikesibao_2_tex");

        IReadOnlyList<ProposedMod> mods = Plan(tree.RootPath).Mods;

        Assert.Equal(["Vicksburg - Dazzling Diva of the Raceway", "Vicksburg - Default"], mods.Select(mod => mod.ModDraft.Name).Order(StringComparer.Ordinal));
        Assert.All(mods, mod => Assert.Equal([ManualReviewReason.SplitFromDump], mod.ManualReviewReasons));
    }

    // The mix a scan of modded game files finds (user, 2026-12-01): skins with their painting, and skins of which only the painting face or the dock card is modded.
    // Each is a mod of its own, also in a copy dragged in under another name; none is a stray file.
    // Only skins, as on the emulator the fault was found on: a bundle that is no skin's turns the check for stray files off.
    [Theory]
    [InlineData("AssetBundles")]
    [InlineData("Game files")]
    public void ModdedGameFilesAreSplitIntoAModEach(string directoryName)
    {
        using DirectoryTreeBuilder tree = new DirectoryTreeBuilder()
            .Bundle($"{directoryName}/painting/gaoxiong")
            .Bundle($"{directoryName}/painting/gaoxiong_tex")
            .Bundle($"{directoryName}/painting/weikesibao_tex")
            .Bundle($"{directoryName}/paintingface/weikesibao_2")
            .Bundle($"{directoryName}/shipyardicon/beierfasite_2");

        IReadOnlyList<ProposedMod> mods = Plan(tree.RootPath).Mods;

        Assert.Equal(4, mods.Count);
        Assert.Contains(mods, mod => mod.ModDraft.Name == "Vicksburg - Dazzling Diva of the Raceway");
        Assert.DoesNotContain(mods.SelectMany(mod => mod.Files), file => file.IsOfOtherSkin);
        Assert.All(mods, mod => Assert.Equal([ManualReviewReason.SplitFromDump], mod.ManualReviewReasons));
    }

    // Only the game's own directory name tells a copy of it; any other directory names its mod.
    [Fact]
    public void AModDirectoryWithAnotherNameKeepsItsName()
    {
        using DirectoryTreeBuilder tree = new DirectoryTreeBuilder()
            .Bundle("Vicksburg Raceway/painting/weikesibao_2_tex");

        ProposedMod mod = Assert.Single(Plan(tree.RootPath).Mods);

        Assert.Equal("Vicksburg Raceway", mod.ModDraft.Name);
        Assert.Empty(mod.ManualReviewReasons);
    }

    private static ImportPlan Plan(string path) =>
        TestImportPlanner.Create().Plan(path, null, TestContext.Current.CancellationToken);
}
