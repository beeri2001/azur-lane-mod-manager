using AzurLaneModManager.Importing.Models.Planning;
using AzurLaneModManager.Importing.Planning;
using AzurLaneModManager.Importing.Reviewing;
using AzurLaneModManager.Importing.Tests.Support;
using AzurLaneModManager.Tests.Support.ShipsAndCharacters;

namespace AzurLaneModManager.Importing.Tests.Reviewing;

/// <summary>
/// Importing again from the review: which directory a mod is read again from (never one that is not a mod's own), that reading it alone gives the same mods as
///  reading it among others, and which mods and issues that replaces.
/// </summary>
public sealed class ReimportTests
{
    private readonly ReimportScope _scope = new ReimportScope();

    [Fact]
    public void AModDirectoryIsReadAgainByItself()
    {
        using DirectoryTreeBuilder tree = new DirectoryTreeBuilder()
            .Bundle("Belfast Maid/painting/beierfasite_2");

        ProposedMod mod = Assert.Single(Plan(tree.RootPath).Mods);

        Assert.Equal(ModLayout.ModDirectory, mod.Layout);
        Assert.Equal(tree.GetFullPath("Belfast Maid"), mod.ReimportDirectoryPath);
    }

    // The other variants and the names depend on the directory above them.
    [Fact]
    public void AVariantReadsItsParentDirectoryAgain()
    {
        using DirectoryTreeBuilder tree = new DirectoryTreeBuilder()
            .Bundle("Belfast Maid/v1/painting/beierfasite_2")
            .Bundle("Belfast Maid/v2/painting/beierfasite_2");

        IReadOnlyList<ProposedMod> mods = Plan(tree.RootPath).Mods;

        Assert.Equal(2, mods.Count);
        Assert.All(mods, mod =>
        {
            Assert.Equal(ModLayout.Variant, mod.Layout);
            Assert.Equal(tree.GetFullPath("Belfast Maid"), mod.ReimportDirectoryPath);
        });
    }

    // Its own source is the parent already, so that is not the directory above it.
    [Fact]
    public void TheVariantOfTheBundlesNextToTheVariantsReadsTheSameDirectoryAgain()
    {
        using DirectoryTreeBuilder tree = new DirectoryTreeBuilder()
            .Bundle("Pack/Belfast Maid/painting/beierfasite_2")
            .Bundle("Pack/Belfast Maid/v1/painting/beierfasite_2");

        IReadOnlyList<ProposedMod> mods = Plan(tree.RootPath).Mods;

        Assert.Equal(2, mods.Count);
        Assert.All(mods, mod => Assert.Equal(tree.GetFullPath("Pack/Belfast Maid"), mod.ReimportDirectoryPath));
    }

    [Fact]
    public void EverySkinOfAMergedDumpReadsTheDumpAgain()
    {
        using DirectoryTreeBuilder tree = new DirectoryTreeBuilder()
            .Bundle("Dump/painting/beierfasite_2")
            .Bundle("Dump/painting/gaoxiong_4");

        IReadOnlyList<ProposedMod> mods = Plan(tree.RootPath).Mods;

        Assert.Equal(2, mods.Count);
        Assert.All(mods, mod =>
        {
            Assert.Equal(ModLayout.MergedDump, mod.Layout);
            Assert.Equal(tree.GetFullPath("Dump"), mod.ReimportDirectoryPath);
        });
    }

    [Fact]
    public void BothHalvesOfAModSplitByTypeReadItsDirectoryAgain()
    {
        using DirectoryTreeBuilder tree = new DirectoryTreeBuilder()
            .Bundle("Belfast Maid/painting/beierfasite_2")
            .Bundle("Belfast Maid/loadingbg/beierfasite_2");

        IReadOnlyList<ProposedMod> mods = Plan(tree.RootPath).Mods;

        Assert.Equal(2, mods.Count);
        Assert.All(mods, mod => Assert.Equal(tree.GetFullPath("Belfast Maid"), mod.ReimportDirectoryPath));
    }

    [Fact]
    public void ALooseBundleHasNoDirectoryToReadAgain()
    {
        using DirectoryTreeBuilder tree = new DirectoryTreeBuilder()
            .Bundle("Small Files/bg_10", "loadingbg/bg_10");

        ProposedMod mod = Assert.Single(Plan(tree.RootPath).Mods);

        Assert.Equal(ModLayout.LooseBundle, mod.Layout);
        Assert.Null(mod.ReimportDirectoryPath);
    }

    // It is a place the bundles of several mods happen to be in, not one mod.
    [Fact]
    public void ALooseGameDirectoryHasNoDirectoryToReadAgain()
    {
        using DirectoryTreeBuilder tree = new DirectoryTreeBuilder()
            .Bundle("spinepainting -New5/jianye_5")
            .Bundle("spinepainting -New5/jianye_5_res");

        ProposedMod mod = Assert.Single(Plan(tree.RootPath).Mods);

        Assert.Equal(ModLayout.LooseGameDirectory, mod.Layout);
        Assert.Null(mod.ReimportDirectoryPath);
    }

    [Theory]
    [InlineData("Belfast Maid", "Belfast Maid/painting/beierfasite_2", "Belfast Maid/loadingbg/beierfasite_2")]
    [InlineData("Belfast Maid", "Belfast Maid/v1/painting/beierfasite_2", "Belfast Maid/v2/painting/beierfasite_2")]
    [InlineData("Belfast Maid", "Belfast Maid/painting/beierfasite_2", "Belfast Maid/v1/painting/beierfasite_2")]
    [InlineData("Dump", "Dump/painting/beierfasite_2", "Dump/painting/gaoxiong_4")]
    public void ReadingADirectoryAloneGivesTheModsItGaveAmongOthers(string directory, string firstBundle, string secondBundle)
    {
        using DirectoryTreeBuilder tree = new DirectoryTreeBuilder()
            .Bundle(firstBundle)
            .Bundle(secondBundle)
            .Bundle("Other Mod/painting/aidang_4");

        List<string> namesAmongOthers = NamesFrom(Plan(tree.RootPath), tree.GetFullPath(directory));
        List<string> namesAlone = NamesFrom(Plan(tree.GetFullPath(directory)), tree.GetFullPath(directory));

        Assert.Equal(2, namesAmongOthers.Count);
        Assert.Equal(namesAmongOthers, namesAlone);
    }

    [Fact]
    public void TheScopeHoldsTheDirectoryAndWhatIsInIt()
    {
        string directory = Path.Combine("C:", "Mods", "Belfast Maid");

        Assert.True(_scope.Includes(directory, directory));
        Assert.True(_scope.Includes(directory, Path.Combine(directory, "v1")));
        Assert.True(_scope.Includes(directory, Path.Combine(directory, "v1", "painting", "beierfasite_2")));
        Assert.True(_scope.Includes(directory.ToUpperInvariant(), Path.Combine(directory, "v1")));
    }

    // A mod with its variants right on a drive.
    [Fact]
    public void TheScopeOfADriveHoldsWhatIsOnIt()
    {
        string drive = Path.GetPathRoot(Path.GetFullPath("."))!;

        Assert.True(_scope.Includes(drive, drive));
        Assert.True(_scope.Includes(drive, Path.Combine(drive, "v1")));
    }

    [Fact]
    public void TheScopeLeavesOutADirectoryWithALongerNameAndTheDirectoryAbove()
    {
        string directory = Path.Combine("C:", "Mods", "Belfast Maid");

        Assert.False(_scope.Includes(directory, $"{directory} 2"));
        Assert.False(_scope.Includes(directory, Path.Combine("C:", "Mods")));
        Assert.False(_scope.Includes(directory, Path.Combine("C:", "Mods", "Other Mod")));
    }

    private static List<string> NamesFrom(ImportPlan plan, string directory)
    {
        IEnumerable<string> query =
            from mod in plan.Mods
            where mod.ReimportDirectoryPath == directory
            orderby mod.ModDraft.Name
            select mod.ModDraft.Name;

        return query.ToList();
    }

    private static ImportPlan Plan(string path) =>
        new ImportPlanner().Plan(path, TestShipsAndCharacters.Index, null, TestContext.Current.CancellationToken);
}
