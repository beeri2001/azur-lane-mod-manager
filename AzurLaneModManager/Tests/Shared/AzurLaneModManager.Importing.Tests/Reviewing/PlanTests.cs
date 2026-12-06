using AzurLaneModManager.Characters;
using AzurLaneModManager.Importing.Models.Planning;
using AzurLaneModManager.Importing.Planning;
using AzurLaneModManager.Importing.Tests.Layouts;
using AzurLaneModManager.Importing.Tests.Support;
using AzurLaneModManager.Ships;
using AzurLaneModManager.Tests.Support.Importing;
using AzurLaneModManager.Tests.Support.ShipsAndCharacters;

namespace AzurLaneModManager.Importing.Tests.Reviewing;

/// <summary>
/// Scenarios 20, 21 and 23 of the importer design: rules about the plan as a whole.
/// Scenario 22 (every file exactly once) is checked by <see cref="ImportPlanAssert.Matches"/> in every scenario test.
/// </summary>
public sealed class PlanTests
{
    [Fact]
    public void TwoModsWithTheSameNameAreBothProposedAndBothNeedAManualReview()
    {
        using DirectoryTreeBuilder tree = new DirectoryTreeBuilder()
            .Bundle("Pack A/Amagi Mod/live2d/tiancheng_cv_2")
            .Bundle("Pack B/Amagi Mod/live2d/tiancheng_cv_2");

        ImportPlan plan = TestImportPlanner.Create().Plan(tree.RootPath, null, TestContext.Current.CancellationToken);

        ExpectedMod[] expectedMods =
        [
            BuildAmagiMod("Pack A/Amagi Mod"),
            BuildAmagiMod("Pack B/Amagi Mod")
        ];
        ImportPlanAssert.Matches(tree, plan, expectedMods, []);
    }

    [Fact]
    public void AnEmptyDirectoryGivesAnEmptyPlan()
    {
        using DirectoryTreeBuilder tree = new DirectoryTreeBuilder();

        ImportPlan plan = TestImportPlanner.Create().Plan(tree.RootPath, null, TestContext.Current.CancellationToken);

        Assert.Empty(plan.Mods);
        Assert.Empty(plan.Issues);
    }

    [Fact]
    public void APathInADirectoryThatDoesNotExistThrowsDirectoryNotFound()
    {
        using DirectoryTreeBuilder tree = new DirectoryTreeBuilder();
        ImportPlanner planner = TestImportPlanner.Create();

        Assert.Throws<DirectoryNotFoundException>(PlanMissingPath);

        void PlanMissingPath() =>
            planner.Plan(tree.GetFullPath("Missing/Deeper"), null, TestContext.Current.CancellationToken);
    }

    [Fact]
    public void APathThatDoesNotExistInAnExistingDirectoryThrowsFileNotFound()
    {
        using DirectoryTreeBuilder tree = new DirectoryTreeBuilder();
        ImportPlanner planner = TestImportPlanner.Create();

        Assert.Throws<FileNotFoundException>(PlanMissingPath);

        void PlanMissingPath() =>
            planner.Plan(tree.GetFullPath("missing"), null, TestContext.Current.CancellationToken);
    }

    [Fact]
    public void ACancelledPlanThrows()
    {
        using DirectoryTreeBuilder tree = MixedModPackTests.BuildMixedModPack();
        using CancellationTokenSource cancellation = new CancellationTokenSource();
        cancellation.Cancel();
        ImportPlanner planner = TestImportPlanner.Create();

        Assert.ThrowsAny<OperationCanceledException>(PlanCancelled);

        void PlanCancelled() =>
            planner.Plan(tree.RootPath, null, cancellation.Token);
    }

    [Fact]
    public void PlanningWithoutTheGamesShipsThrows()
    {
        using DirectoryTreeBuilder tree = MixedModPackTests.BuildMixedModPack();
        ImportPlanner planner = TestImportPlanner.Create(new ShipIndex([]));

        Assert.Throws<InvalidOperationException>(PlanWithoutShips);

        void PlanWithoutShips() =>
            planner.Plan(tree.RootPath, null, TestContext.Current.CancellationToken);
    }

    // Without the characters, every painting of one would become a mod of its own.
    [Fact]
    public void PlanningWithoutTheGamesCharactersThrows()
    {
        using DirectoryTreeBuilder tree = MixedModPackTests.BuildMixedModPack();
        ImportPlanner planner = TestImportPlanner.Create(TestShips.Index, new CharacterIndex([]));

        Assert.Throws<InvalidOperationException>(PlanWithoutCharacters);

        void PlanWithoutCharacters() =>
            planner.Plan(tree.RootPath, null, TestContext.Current.CancellationToken);
    }

    [Fact]
    public void PlanningChangesNothingOnDisk()
    {
        using DirectoryTreeBuilder tree = MixedModPackTests.BuildMixedModPack();
        List<string> before = TakeSnapshot(tree);

        TestImportPlanner.Create().Plan(tree.RootPath, null, TestContext.Current.CancellationToken);

        List<string> after = TakeSnapshot(tree);
        Assert.Equal(before, after);
    }

    private static ExpectedMod BuildAmagiMod(string source) =>
        new ExpectedMod
        {
            Name = "Amagi Mod",
            Category = "skin",
            SubCategory = "live2d",
            ShipOrCharacterIds = [TestShips.AmagiCv],
            Layout = ModLayout.ModDirectory,
            Source = source,
            ManualReviewReasons = [ManualReviewReason.NameNotUnique],
            Files = [($"{source}/live2d/tiancheng_cv_2", "AssetBundles/live2d/tiancheng_cv_2")]
        };

    // Every directory and file under the root with its write time, and every file's size.
    private static List<string> TakeSnapshot(DirectoryTreeBuilder tree)
    {
        IEnumerable<string> directoryQuery =
            from directoryPath in Directory.EnumerateDirectories(tree.RootPath, "*", SearchOption.AllDirectories)
            select $"{tree.GetRelativePath(directoryPath)}/ {Directory.GetLastWriteTimeUtc(directoryPath):O}";

        IEnumerable<string> fileQuery =
            from filePath in Directory.EnumerateFiles(tree.RootPath, "*", SearchOption.AllDirectories)
            let file = new FileInfo(filePath)
            select $"{tree.GetRelativePath(filePath)} {file.Length} {file.LastWriteTimeUtc:O}";

        List<string> snapshot = [.. directoryQuery, .. fileQuery];
        snapshot.Sort(StringComparer.Ordinal);
        return snapshot;
    }
}
