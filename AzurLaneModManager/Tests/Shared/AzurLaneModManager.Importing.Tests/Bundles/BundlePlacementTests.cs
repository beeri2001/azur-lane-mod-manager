using AzurLaneModManager.Importing.Models.Planning;
using AzurLaneModManager.Importing.Planning;
using AzurLaneModManager.Importing.Tests.Support;
using AzurLaneModManager.Tests.Support.ShipsAndCharacters;

namespace AzurLaneModManager.Importing.Tests.Bundles;

/// <summary>
/// Every file goes to the game path its bundle names inside it, whatever it is called and wherever it is (user, 2026-10-22); a file that cannot be one of the mod's
///  game files is left out, and the mod waits for the user's approval.
/// </summary>
public sealed class BundlePlacementTests
{
    private const string BelfastDirectory = "Belfast Maid";

    [Fact]
    public void ARenamedBundleGoesToTheGamePathItsBundleNames()
    {
        using DirectoryTreeBuilder tree = new DirectoryTreeBuilder()
            .Bundle($"{BelfastDirectory}/painting/renamed", "painting/beierfasite_2");

        ImportPlan plan = new ImportPlanner().Plan(tree.RootPath, TestShipsAndCharacters.Index, null, TestContext.Current.CancellationToken);

        ExpectedMod expectedMod = CreateBelfast(
            [($"{BelfastDirectory}/painting/renamed", "AssetBundles/painting/beierfasite_2")],
            namedOtherwise: [$"{BelfastDirectory}/painting/renamed"]);
        ImportPlanAssert.Matches(tree, plan, [expectedMod], []);
    }

    // The kind follows from where the bundle goes, not from the directory it was in.
    [Fact]
    public void ABundleInAnotherGameDirectoryGoesWhereItsBundleSaysWhichDecidesTheKind()
    {
        using DirectoryTreeBuilder tree = new DirectoryTreeBuilder()
            .Bundle($"{BelfastDirectory}/live2d/beierfasite_2", "painting/beierfasite_2");

        ImportPlan plan = new ImportPlanner().Plan(tree.RootPath, TestShipsAndCharacters.Index, null, TestContext.Current.CancellationToken);

        ExpectedMod expectedMod = CreateBelfast(
            [($"{BelfastDirectory}/live2d/beierfasite_2", "AssetBundles/painting/beierfasite_2")],
            namedOtherwise: [$"{BelfastDirectory}/live2d/beierfasite_2"]);
        ImportPlanAssert.Matches(tree, plan, [expectedMod], []);
    }

    [Fact]
    public void AFileThatIsNotABundleIsLeftOutAndTheModWaitsForApproval()
    {
        using DirectoryTreeBuilder tree = new DirectoryTreeBuilder()
            .Bundle($"{BelfastDirectory}/painting/beierfasite_2")
            .File($"{BelfastDirectory}/painting/beierfasite_2_tex");

        ImportPlan plan = new ImportPlanner().Plan(tree.RootPath, TestShipsAndCharacters.Index, null, TestContext.Current.CancellationToken);

        ExpectedMod expectedMod = CreateBelfast(
            [($"{BelfastDirectory}/painting/beierfasite_2", "AssetBundles/painting/beierfasite_2")],
            manualReviewReasons: [ManualReviewReason.FilesLeftOut],
            leftOut: [$"{BelfastDirectory}/painting/beierfasite_2_tex"]);
        ExpectedIssue expectedIssue = new ExpectedIssue($"{BelfastDirectory}/painting/beierfasite_2_tex", ImportIssueKind.NotRecognized, ImportIssueReason.NotUnityBundle);
        ImportPlanAssert.Matches(tree, plan, [expectedMod], [expectedIssue]);
    }

    [Fact]
    public void ADamagedBundleIsLeftOut()
    {
        using DirectoryTreeBuilder tree = new DirectoryTreeBuilder()
            .Bundle($"{BelfastDirectory}/painting/beierfasite_2")
            .DamagedBundle($"{BelfastDirectory}/painting/beierfasite_2_tex", "painting/beierfasite_2_tex");

        ImportPlan plan = new ImportPlanner().Plan(tree.RootPath, TestShipsAndCharacters.Index, null, TestContext.Current.CancellationToken);

        ExpectedMod expectedMod = CreateBelfast(
            [($"{BelfastDirectory}/painting/beierfasite_2", "AssetBundles/painting/beierfasite_2")],
            manualReviewReasons: [ManualReviewReason.FilesLeftOut],
            leftOut: [$"{BelfastDirectory}/painting/beierfasite_2_tex"]);
        ExpectedIssue expectedIssue = new ExpectedIssue($"{BelfastDirectory}/painting/beierfasite_2_tex", ImportIssueKind.NotRecognized, ImportIssueReason.DamagedBundle);
        ImportPlanAssert.Matches(tree, plan, [expectedMod], [expectedIssue]);
    }

    // A file another program holds open without sharing it; only Windows refuses to open such a file.
    [Fact]
    public void AFileThatCannotBeOpenedIsLeftOut()
    {
        Assert.SkipUnless(OperatingSystem.IsWindows(), "Only Windows keeps a file that another program holds from being opened.");
        using DirectoryTreeBuilder tree = new DirectoryTreeBuilder()
            .Bundle($"{BelfastDirectory}/painting/beierfasite_2")
            .Bundle($"{BelfastDirectory}/painting/beierfasite_2_tex");
        using FileStream heldFile = new FileStream(tree.GetFullPath($"{BelfastDirectory}/painting/beierfasite_2_tex"), FileMode.Open, FileAccess.Read, FileShare.None);

        ImportPlan plan = new ImportPlanner().Plan(tree.RootPath, TestShipsAndCharacters.Index, null, TestContext.Current.CancellationToken);

        ExpectedMod expectedMod = CreateBelfast(
            [($"{BelfastDirectory}/painting/beierfasite_2", "AssetBundles/painting/beierfasite_2")],
            manualReviewReasons: [ManualReviewReason.FilesLeftOut],
            leftOut: [$"{BelfastDirectory}/painting/beierfasite_2_tex"]);
        ExpectedIssue expectedIssue = new ExpectedIssue($"{BelfastDirectory}/painting/beierfasite_2_tex", ImportIssueKind.NotRecognized, ImportIssueReason.UnreadableFile);
        ImportPlanAssert.Matches(tree, plan, [expectedMod], [expectedIssue]);
    }

    // A mod has each game file once: of two files naming the same game path, the one named for it stays, and of two named alike, the one first by its path.
    [Fact]
    public void OfTwoFilesNamingOneGamePathTheSecondIsLeftOut()
    {
        using DirectoryTreeBuilder tree = new DirectoryTreeBuilder()
            .Bundle($"{BelfastDirectory}/painting/beierfasite_2")
            .Bundle($"{BelfastDirectory}/painting/beierfasite_2_copy", "painting/beierfasite_2");

        ImportPlan plan = new ImportPlanner().Plan(tree.RootPath, TestShipsAndCharacters.Index, null, TestContext.Current.CancellationToken);

        ExpectedMod expectedMod = CreateBelfast(
            [($"{BelfastDirectory}/painting/beierfasite_2", "AssetBundles/painting/beierfasite_2")],
            manualReviewReasons: [ManualReviewReason.FilesLeftOut],
            leftOut: [$"{BelfastDirectory}/painting/beierfasite_2_copy"]);
        ExpectedIssue expectedIssue = new ExpectedIssue($"{BelfastDirectory}/painting/beierfasite_2_copy", ImportIssueKind.NotRecognized, ImportIssueReason.SameGamePath, "painting/beierfasite_2");
        ImportPlanAssert.Matches(tree, plan, [expectedMod], [expectedIssue]);
    }

    // Some mods hold another version of a file under a name of its own ("1"), which comes first by its path.
    [Fact]
    public void OfTwoFilesNamingOneGamePathTheOneNamedForItStays()
    {
        using DirectoryTreeBuilder tree = new DirectoryTreeBuilder()
            .Bundle($"{BelfastDirectory}/painting/1", "painting/beierfasite_2")
            .Bundle($"{BelfastDirectory}/painting/beierfasite_2");

        ImportPlan plan = new ImportPlanner().Plan(tree.RootPath, TestShipsAndCharacters.Index, null, TestContext.Current.CancellationToken);

        ExpectedMod expectedMod = CreateBelfast(
            [($"{BelfastDirectory}/painting/beierfasite_2", "AssetBundles/painting/beierfasite_2")],
            manualReviewReasons: [ManualReviewReason.FilesLeftOut],
            leftOut: [$"{BelfastDirectory}/painting/1"]);
        ExpectedIssue expectedIssue = new ExpectedIssue($"{BelfastDirectory}/painting/1", ImportIssueKind.NotRecognized, ImportIssueReason.SameGamePath, "painting/beierfasite_2");
        ImportPlanAssert.Matches(tree, plan, [expectedMod], [expectedIssue]);
    }

    [Fact]
    public void AModWhoseFilesAreAllLeftOutIsNotProposed()
    {
        using DirectoryTreeBuilder tree = new DirectoryTreeBuilder()
            .File($"{BelfastDirectory}/painting/beierfasite_2");

        ImportPlan plan = new ImportPlanner().Plan(tree.RootPath, TestShipsAndCharacters.Index, null, TestContext.Current.CancellationToken);

        ExpectedIssue expectedIssue = new ExpectedIssue($"{BelfastDirectory}/painting/beierfasite_2", ImportIssueKind.NotRecognized, ImportIssueReason.NotUnityBundle);
        ImportPlanAssert.Matches(tree, plan, [], [expectedIssue]);
    }

    [Fact]
    public void ReportsHowManyOfTheBundlesItHasRead()
    {
        using DirectoryTreeBuilder tree = new DirectoryTreeBuilder()
            .Bundle($"{BelfastDirectory}/painting/beierfasite_2")
            .Bundle($"{BelfastDirectory}/painting/beierfasite_2_tex")
            .Bundle($"{BelfastDirectory}/paintingface/beierfasite_2");
        RecordingProgress progress = new RecordingProgress();

        new ImportPlanner().Plan(tree.RootPath, TestShipsAndCharacters.Index, progress, TestContext.Current.CancellationToken);

        ImportPlanningProgress last = progress.Reports[^1];
        Assert.Equal((3, 3), (last.ReadBundleCount, last.BundleCount));
        Assert.All(progress.Reports, report => Assert.Equal(3, report.BundleCount));
        Assert.Equal(progress.Reports.Select(report => report.ReadBundleCount).Order(), progress.Reports.Select(report => report.ReadBundleCount));
    }

    // Several directories and files are read as one: one count over all their bundles.
    [Fact]
    public void ReportsOneCountForTheBundlesOfSeveralPaths()
    {
        using DirectoryTreeBuilder tree = new DirectoryTreeBuilder()
            .Bundle($"{BelfastDirectory}/painting/beierfasite_2")
            .Bundle($"{BelfastDirectory}/painting/beierfasite_2_tex")
            .Bundle("Amagi Mod/live2d/tiancheng_cv_2")
            .Bundle("bg_10", "loadingbg/bg_10");
        RecordingProgress progress = new RecordingProgress();
        List<string> paths = [tree.GetFullPath(BelfastDirectory), tree.GetFullPath("Amagi Mod"), tree.GetFullPath("bg_10")];

        new ImportPlanner().Plan(paths, TestShipsAndCharacters.Index, progress, TestContext.Current.CancellationToken);

        ImportPlanningProgress last = progress.Reports[^1];
        Assert.Equal((4, 4), (last.ReadBundleCount, last.BundleCount));
        Assert.All(progress.Reports, report => Assert.Equal(4, report.BundleCount));
        Assert.Equal(progress.Reports.Select(report => report.ReadBundleCount).Order(), progress.Reports.Select(report => report.ReadBundleCount));
    }

    private static ExpectedMod CreateBelfast(IReadOnlyList<(string Source, string? Target)> files, IReadOnlyList<ManualReviewReason>? manualReviewReasons = null, IReadOnlyList<string>? namedOtherwise = null, IReadOnlyList<string>? leftOut = null) =>
        new ExpectedMod
        {
            Name = BelfastDirectory,
            Category = "skin",
            SubCategory = "static",
            ShipOrCharacterIds = [TestShips.Belfast],
            Layout = ModLayout.ModDirectory,
            Source = BelfastDirectory,
            ManualReviewReasons = manualReviewReasons ?? [],
            Files = files,
            NamedOtherwise = namedOtherwise ?? [],
            LeftOut = leftOut ?? []
        };

    // Keeps every report as it is made, on the planner's own thread (Progress<T> would hand them on later).
    private sealed class RecordingProgress : IProgress<ImportPlanningProgress>
    {
        public List<ImportPlanningProgress> Reports { get; } = [];

        public void Report(ImportPlanningProgress value) =>
            Reports.Add(value);
    }
}
