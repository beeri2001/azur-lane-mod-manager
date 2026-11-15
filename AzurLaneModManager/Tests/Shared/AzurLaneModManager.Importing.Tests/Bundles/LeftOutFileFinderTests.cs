using AzurLaneModManager.Importing.Models.Planning;
using AzurLaneModManager.Importing.Models.Reviewing;
using AzurLaneModManager.Importing.Planning;
using AzurLaneModManager.Importing.Reviewing;
using AzurLaneModManager.Importing.Tests.Support;
using AzurLaneModManager.Tests.Support.ShipsAndCharacters;

namespace AzurLaneModManager.Importing.Tests.Bundles;

public sealed class LeftOutFileFinderTests
{
    private const string BelfastDirectory = "Belfast Maid";

    private readonly LeftOutFileFinder _finder = new LeftOutFileFinder();

    // A file at the top of a mod pack belongs to no mod; those in a mod's own directory are its unused files.
    [Fact]
    public void LeavesOutOnlyTheIssuesNoModKeeps()
    {
        using DirectoryTreeBuilder tree = new DirectoryTreeBuilder()
            .Text("readme.txt")
            .Bundle($"{BelfastDirectory}/painting/beierfasite_2")
            .Text($"{BelfastDirectory}/notes.txt")
            .Image($"{BelfastDirectory}/screens/1.png")
            .Image($"{BelfastDirectory}/screens/2.png")
            .Bundle("Takao Bunny/painting/gaoxiong_4");
        ImportPlan plan = new ImportPlanner().Plan(tree.RootPath, TestShipsAndCharacters.Index, null, TestContext.Current.CancellationToken);

        IReadOnlyList<ImportIssue> leftOutIssues = _finder.FindLeftOutIssues(plan);

        Assert.Equal([tree.GetFullPath("readme.txt")], leftOutIssues.Select(issue => issue.Path));
    }

    [Fact]
    public void GivesEachUnusedFileTheImportersIssueForIt()
    {
        using DirectoryTreeBuilder tree = new DirectoryTreeBuilder()
            .Bundle($"{BelfastDirectory}/painting/beierfasite_2")
            .Text($"{BelfastDirectory}/readme.txt");
        ImportPlan plan = new ImportPlanner().Plan(tree.RootPath, TestShipsAndCharacters.Index, null, TestContext.Current.CancellationToken);
        ReviewedMod mod = new ReviewedMod(Assert.Single(plan.Mods));

        ModLeftOutFiles files = Assert.Single(_finder.FindForMods([mod], plan.Issues));

        LeftOutFile unusedFile = Assert.Single(files.UnusedFiles);
        Assert.Equal("readme.txt", unusedFile.Path);
        Assert.Equal(tree.GetFullPath($"{BelfastDirectory}/readme.txt"), unusedFile.Issue?.Path);
    }

    // A mod reviewed again, after a failed upload, has no importer's issues with it.
    [Fact]
    public void GivesAnUnusedFileNoIssueWithoutTheImportersIssues()
    {
        using DirectoryTreeBuilder tree = new DirectoryTreeBuilder()
            .Bundle($"{BelfastDirectory}/painting/beierfasite_2")
            .Text($"{BelfastDirectory}/readme.txt");
        ImportPlan plan = new ImportPlanner().Plan(tree.RootPath, TestShipsAndCharacters.Index, null, TestContext.Current.CancellationToken);
        ReviewedMod mod = new ReviewedMod(Assert.Single(plan.Mods));

        ModLeftOutFiles files = Assert.Single(_finder.FindForMods([mod], []));

        LeftOutFile unusedFile = Assert.Single(files.UnusedFiles);
        Assert.Equal("readme.txt", unusedFile.Path);
        Assert.Null(unusedFile.Issue);
    }

    // The skins of a dump have no directory of their own, so they keep no unused files.
    [Fact]
    public void ListsAFileLeftOutOfAModWithoutADirectoryOfItsOwn()
    {
        const string DumpDirectory = "dump";
        using DirectoryTreeBuilder tree = new DirectoryTreeBuilder()
            .Bundle($"{DumpDirectory}/painting/aerbien_4")
            .Bundle($"{DumpDirectory}/painting/aerbien_4_tex")
            .Bundle($"{DumpDirectory}/painting/aerbien_4_copy", "painting/aerbien_4")
            .Bundle($"{DumpDirectory}/painting/shi_2")
            .Bundle($"{DumpDirectory}/painting/shi_2_rw_tex");
        ImportPlan plan = new ImportPlanner().Plan(tree.RootPath, TestShipsAndCharacters.Index, null, TestContext.Current.CancellationToken);
        IEnumerable<ReviewedMod> modQuery =
            from proposedMod in plan.Mods
            select new ReviewedMod(proposedMod);

        List<ReviewedMod> mods = modQuery.ToList();

        IReadOnlyList<ModLeftOutFiles> modFiles = _finder.FindForMods(mods, plan.Issues);

        LeftOutFile leftOutFile = Assert.Single(modFiles.SelectMany(files => files.LeftOutFiles));
        Assert.Equal(tree.GetFullPath($"{DumpDirectory}/painting/aerbien_4_copy"), leftOutFile.Path);
        Assert.Equal(ImportIssueReason.SameGamePath, leftOutFile.Issue?.Reason);
        Assert.All(modFiles, files => Assert.Empty(files.LeftOutFileKeepers));
    }

    [Fact]
    public void NamesTheModThatKeepsAFileLeftOutAsAnUnusedFile()
    {
        using DirectoryTreeBuilder tree = new DirectoryTreeBuilder()
            .Bundle($"{BelfastDirectory}/painting/beierfasite_2")
            .File($"{BelfastDirectory}/painting/beierfasite_2_tex");
        ImportPlan plan = new ImportPlanner().Plan(tree.RootPath, TestShipsAndCharacters.Index, null, TestContext.Current.CancellationToken);
        ReviewedMod mod = new ReviewedMod(Assert.Single(plan.Mods));

        ModLeftOutFiles files = Assert.Single(_finder.FindForMods([mod], plan.Issues));

        Assert.Empty(files.LeftOutFiles);
        Assert.Same(mod, Assert.Single(files.LeftOutFileKeepers));
    }
}
