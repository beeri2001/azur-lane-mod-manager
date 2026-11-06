using AzurLaneModManager.Importing.Models.Planning;
using AzurLaneModManager.Importing.Planning;
using AzurLaneModManager.Importing.Tests.Support;
using AzurLaneModManager.Tests.Support;

namespace AzurLaneModManager.Importing.Tests;

/// <summary>
/// The previews of the mods split off a merged dump: an image in the dump's directory named after a split mod is its preview (user, 2026-11-06).
/// </summary>
public sealed class SplitModPreviewTests
{
    private const string DumpDirectory = "Vicksburg";

    // As the pack this comes from: an image of each form of a skin, a small copy of each image, and a credit image of the creator.
    [Fact]
    public void EachSplitModGetsTheLargestImageNamedAfterIt()
    {
        using DirectoryTreeBuilder tree = new DirectoryTreeBuilder()
            .Bundle($"{DumpDirectory}/painting/weikesibao")
            .Bundle($"{DumpDirectory}/painting/weikesibao_2")
            .Bundle($"{DumpDirectory}/painting/weikesibao_3")
            .Image($"{DumpDirectory}/find me at.png", size: 100)
            .Image($"{DumpDirectory}/Vicksburg Default.png", size: 300)
            .Image($"{DumpDirectory}/Vicksburg Default_p.png", size: 50)
            .Image($"{DumpDirectory}/Vicksburg Dazzling Diva of the Raceway 1.png", size: 300)
            .Image($"{DumpDirectory}/Vicksburg Dazzling Diva of the Raceway 1_p.png", size: 50)
            .Image($"{DumpDirectory}/Vicksburg Dazzling Diva of the Raceway 2.png", size: 250);

        ImportPlan plan = new ImportPlanner().Plan(tree.RootPath, TestShips.Index, null, TestContext.Current.CancellationToken);

        ExpectedMod[] expectedMods =
        [
            BuildSplitMod("Vicksburg", ["weikesibao"], $"{DumpDirectory}/Vicksburg Default.png"),
            BuildSplitMod("Vicksburg - Dazzling Diva of the Raceway", ["weikesibao_2", "weikesibao_3"], $"{DumpDirectory}/Vicksburg Dazzling Diva of the Raceway 1.png")
        ];
        ExpectedIssue[] expectedIssues =
        [
            new ExpectedIssue($"{DumpDirectory}/Vicksburg Dazzling Diva of the Raceway 1_p.png", ImportIssueKind.Ignored, ImportIssueReason.NonPrimaryPreview),
            new ExpectedIssue($"{DumpDirectory}/Vicksburg Dazzling Diva of the Raceway 2.png", ImportIssueKind.Ignored, ImportIssueReason.NonPrimaryPreview),
            new ExpectedIssue($"{DumpDirectory}/Vicksburg Default_p.png", ImportIssueKind.Ignored, ImportIssueReason.NonPrimaryPreview),
            new ExpectedIssue($"{DumpDirectory}/find me at.png", ImportIssueKind.Ignored, ImportIssueReason.NonPrimaryPreview)
        ];
        ImportPlanAssert.Matches(tree, plan, expectedMods, expectedIssues);
    }

    // The names are compared on their letters and digits only, ignoring case; a word of the pack's own after the name says nothing of which skin the image shows.
    [Fact]
    public void AnImageGoesToTheSplitModItIsNamedAfterUnlessAnotherWordFollows()
    {
        using DirectoryTreeBuilder tree = new DirectoryTreeBuilder()
            .Bundle($"{DumpDirectory}/painting/weikesibao")
            .Bundle($"{DumpDirectory}/painting/weikesibao_2")
            .Image($"{DumpDirectory}/vicksburg - dazzling_diva of the raceway 2.png", size: 300)
            .Image($"{DumpDirectory}/Vicksburg.png", size: 300)
            .Image($"{DumpDirectory}/VicksburgRacing.png", size: 400);

        ImportPlan plan = new ImportPlanner().Plan(tree.RootPath, TestShips.Index, null, TestContext.Current.CancellationToken);

        ExpectedMod[] expectedMods =
        [
            BuildSplitMod("Vicksburg", ["weikesibao"], $"{DumpDirectory}/Vicksburg.png"),
            BuildSplitMod("Vicksburg - Dazzling Diva of the Raceway", ["weikesibao_2"], $"{DumpDirectory}/vicksburg - dazzling_diva of the raceway 2.png")
        ];
        ExpectedIssue expectedIssue = new ExpectedIssue($"{DumpDirectory}/VicksburgRacing.png", ImportIssueKind.Ignored, ImportIssueReason.NonPrimaryPreview);
        ImportPlanAssert.Matches(tree, plan, expectedMods, [expectedIssue]);
    }

    // The game's other skins count as names too, so the image of a skin the dump does not hold does not go to the mod of a shorter name.
    [Fact]
    public void AnImageOfASkinTheDumpDoesNotHoldGoesToNone()
    {
        using DirectoryTreeBuilder tree = new DirectoryTreeBuilder()
            .Bundle($"{DumpDirectory}/painting/weikesibao")
            .Bundle($"{DumpDirectory}/painting/shi_2")
            .Image($"{DumpDirectory}/Vicksburg Dazzling Diva of the Raceway.png", size: 400)
            .Image($"{DumpDirectory}/Vicksburg Default.png", size: 300);

        ImportPlan plan = new ImportPlanner().Plan(tree.RootPath, TestShips.Index, null, TestContext.Current.CancellationToken);

        ExpectedMod[] expectedMods =
        [
            new ExpectedMod
            {
                Name = "Lion - shi_2",
                Category = "skin",
                SubCategory = "static",
                ShipIds = [TestShips.Lion],
                Layout = ModLayout.MergedDump,
                Source = DumpDirectory,
                ManualReviewReasons = [ManualReviewReason.SplitFromDump],
                Files = [($"{DumpDirectory}/painting/shi_2", "AssetBundles/painting/shi_2")]
            },
            BuildSplitMod("Vicksburg", ["weikesibao"], $"{DumpDirectory}/Vicksburg Default.png")
        ];
        ExpectedIssue expectedIssue = new ExpectedIssue($"{DumpDirectory}/Vicksburg Dazzling Diva of the Raceway.png", ImportIssueKind.Ignored, ImportIssueReason.NonPrimaryPreview);
        ImportPlanAssert.Matches(tree, plan, expectedMods, [expectedIssue]);
    }

    private static ExpectedMod BuildSplitMod(string name, string[] paintingKeys, string? preview) =>
        new ExpectedMod
        {
            Name = name,
            Category = "skin",
            SubCategory = "static",
            ShipIds = [TestShips.Vicksburg],
            Layout = ModLayout.MergedDump,
            Source = DumpDirectory,
            Preview = preview,
            ManualReviewReasons = [ManualReviewReason.SplitFromDump],
            Files = [.. paintingKeys.Select(paintingKey => ($"{DumpDirectory}/painting/{paintingKey}", $"AssetBundles/painting/{paintingKey}"))]
        };
}
