using AzurLaneModManager.Importing.Models.Planning;
using AzurLaneModManager.Importing.Planning;
using AzurLaneModManager.Importing.Tests.Support;
using AzurLaneModManager.Tests.Support.Importing;
using AzurLaneModManager.Tests.Support.ShipsAndCharacters;

namespace AzurLaneModManager.Importing.Tests.Layouts;

/// <summary>
/// One plan for several directories and files, as dropped on the import page together: the items of one directory planned as that directory with only them in it.
/// </summary>
public sealed class SeveralPathsTests
{
    private const string AmagiDirectory = "Amagi Mod";
    private const string BelfastDirectory = "Belfast Mod";

    private static readonly ExpectedMod AmagiMod = new ExpectedMod
    {
        Name = AmagiDirectory,
        Category = "skin",
        SubCategory = "live2d",
        ShipOrCharacterIds = [TestShips.AmagiCv],
        Layout = ModLayout.ModDirectory,
        Source = AmagiDirectory,
        Files = [($"{AmagiDirectory}/live2d/tiancheng_cv_2", "AssetBundles/live2d/tiancheng_cv_2")]
    };

    private static readonly ExpectedMod BelfastMod = new ExpectedMod
    {
        Name = BelfastDirectory,
        Category = "skin",
        SubCategory = "static",
        ShipOrCharacterIds = [TestShips.Belfast],
        Layout = ModLayout.ModDirectory,
        Source = BelfastDirectory,
        Files = [($"{BelfastDirectory}/painting/beierfasite_2", "AssetBundles/painting/beierfasite_2")]
    };

    [Fact]
    public void TwoModDirectoriesGiveBothMods()
    {
        using DirectoryTreeBuilder tree = new DirectoryTreeBuilder()
            .Bundle($"{AmagiDirectory}/live2d/tiancheng_cv_2")
            .Bundle($"{BelfastDirectory}/painting/beierfasite_2");

        ImportPlan plan = Plan(tree, AmagiDirectory, BelfastDirectory);

        ImportPlanAssert.Matches(tree, plan, [AmagiMod, BelfastMod], []);
    }

    // Files chosen in one directory give the plan of that directory with only them in it; what was not chosen is not part of the import.
    [Fact]
    public void FilesFromOneDirectoryArePlannedAsTheirDirectoryWithOnlyThem()
    {
        using DirectoryTreeBuilder tree = new DirectoryTreeBuilder()
            .Bundle("Takao Bunny/gaoxiong_4", "painting/gaoxiong_4")
            .Bundle("Takao Bunny/gaoxiong_4_tex", "painting/gaoxiong_4_tex")
            .Image("Takao Bunny/preview.png", 100)
            .Bundle("Takao Bunny/aidang_9_tex", "painting/aidang_9_tex");
        using DirectoryTreeBuilder onlyChosenTree = new DirectoryTreeBuilder()
            .Bundle("Takao Bunny/gaoxiong_4", "painting/gaoxiong_4")
            .Bundle("Takao Bunny/gaoxiong_4_tex", "painting/gaoxiong_4_tex")
            .Image("Takao Bunny/preview.png", 100);

        ImportPlan plan = Plan(tree, "Takao Bunny/gaoxiong_4", "Takao Bunny/gaoxiong_4_tex", "Takao Bunny/preview.png");
        ImportPlan directoryPlan = Plan(onlyChosenTree, "Takao Bunny");

        Assert.Equal(Describe(onlyChosenTree, directoryPlan), Describe(tree, plan));
        Assert.NotEmpty(plan.Mods);
    }

    // Everything chosen in one directory, its game directories included, gives the plan of that directory with only them in it: one mod per skin, with its bundles
    //  from every game directory and the image beside them (user, 2026-11-07).
    [Fact]
    public void DirectoriesAndFilesFromOneDirectoryArePlannedAsTheirDirectoryWithOnlyThem()
    {
        using DirectoryTreeBuilder tree = new DirectoryTreeBuilder()
            .Bundle("Takao Bunny/painting/gaoxiong_4")
            .Bundle("Takao Bunny/painting/gaoxiong_4_tex")
            .Bundle("Takao Bunny/paintingface/gaoxiong_4")
            .Bundle("Takao Bunny/shipyardicon/gaoxiong_4")
            .Image("Takao Bunny/Takao Bunny.png", 100)
            .Image("Takao Bunny/not chosen.png", 100);
        using DirectoryTreeBuilder onlyChosenTree = new DirectoryTreeBuilder()
            .Bundle("Takao Bunny/painting/gaoxiong_4")
            .Bundle("Takao Bunny/painting/gaoxiong_4_tex")
            .Bundle("Takao Bunny/paintingface/gaoxiong_4")
            .Bundle("Takao Bunny/shipyardicon/gaoxiong_4")
            .Image("Takao Bunny/Takao Bunny.png", 100);

        ImportPlan plan = Plan(tree, "Takao Bunny/painting", "Takao Bunny/paintingface", "Takao Bunny/shipyardicon", "Takao Bunny/Takao Bunny.png");
        ImportPlan directoryPlan = Plan(onlyChosenTree, "Takao Bunny");

        Assert.Equal(Describe(onlyChosenTree, directoryPlan), Describe(tree, plan));
        ProposedMod mod = Assert.Single(plan.Mods);
        Assert.Equal(4, mod.Files.Count);
    }

    [Fact]
    public void ADirectoryAndAFileBesideItGiveTheModsOfBoth()
    {
        using DirectoryTreeBuilder tree = new DirectoryTreeBuilder()
            .Bundle($"{AmagiDirectory}/live2d/tiancheng_cv_2")
            .Bundle("bg_10", "loadingbg/bg_10");

        ImportPlan plan = Plan(tree, "bg_10", AmagiDirectory);

        ExpectedMod looseBundle = new ExpectedMod
        {
            Name = "bg_10",
            Category = "loading-screen",
            Layout = ModLayout.LooseBundle,
            Source = ".",
            Files = [("bg_10", "AssetBundles/loadingbg/bg_10")]
        };
        ImportPlanAssert.Matches(tree, plan, [looseBundle, AmagiMod], []);
    }

    // A directory or file inside another one that was chosen, or chosen twice, is read once, as part of the outer one.
    [Fact]
    public void APathInsideAnotherChosenDirectoryIsReadOnce()
    {
        using DirectoryTreeBuilder tree = new DirectoryTreeBuilder()
            .Bundle($"Pack/{AmagiDirectory}/live2d/tiancheng_cv_2")
            .Bundle($"Pack/{BelfastDirectory}/painting/beierfasite_2");

        ImportPlan plan = Plan(tree, $"Pack/{AmagiDirectory}", "Pack", $"Pack/{BelfastDirectory}/painting/beierfasite_2", "Pack");

        Assert.Equal([$"Pack/{AmagiDirectory}", $"Pack/{BelfastDirectory}"], plan.Mods.Select(mod => tree.GetRelativePath(mod.SourcePath)));
        ImportPlanAssert.AssertEveryFileAccountedForOnce(tree, plan);
    }

    [Fact]
    public void APathThatDoesNotExistAmongOthersThrowsFileNotFound()
    {
        using DirectoryTreeBuilder tree = new DirectoryTreeBuilder()
            .Bundle($"{AmagiDirectory}/live2d/tiancheng_cv_2");

        Assert.Throws<FileNotFoundException>(PlanWithMissingPath);

        void PlanWithMissingPath() =>
            Plan(tree, AmagiDirectory, "missing");
    }

    [Fact]
    public void NoPathsThrow()
    {
        ImportPlanner planner = TestImportPlanner.Create();

        Assert.Throws<ArgumentException>(PlanNothing);

        void PlanNothing() =>
            planner.Plan([], null, TestContext.Current.CancellationToken);
    }

    private static ImportPlan Plan(DirectoryTreeBuilder tree, params string[] relativePaths) =>
        TestImportPlanner.Create().Plan(relativePaths.Select(tree.GetFullPath).ToList(), null, TestContext.Current.CancellationToken);

    // Each mod's name, layout, files and preview, and each issue, with paths within the tree, so plans of two trees compare.
    private static List<string> Describe(DirectoryTreeBuilder tree, ImportPlan plan)
    {
        IEnumerable<string> modQuery =
            from mod in plan.Mods
            let files = string.Join(", ", mod.Files.Select(file => tree.GetRelativePath(file.SourcePath)))
            let preview = mod.PreviewImagePath is null ? "-" : tree.GetRelativePath(mod.PreviewImagePath)
            select $"{mod.ModDraft.Name} ({mod.Layout}): {files}; preview {preview}";

        IEnumerable<string> issueQuery =
            from issue in plan.Issues
            select $"{tree.GetRelativePath(issue.Path)}: {issue.Reason}";

        return [.. modQuery, .. issueQuery];
    }
}
