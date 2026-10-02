using AzurLaneModManager.Importing.Planning;
using AzurLaneModManager.Tests.Support;

namespace AzurLaneModManager.Tests.Importing;

/// <summary>
/// Scenarios 18 and 19 of the importer design: mods that break a rule.
/// </summary>
public sealed class InvalidModTests
{
    private static readonly ExpectedMod BelfastMod = new ExpectedMod
    {
        Name = "Belfast Maid",
        Category = "skin",
        SubCategory = "static",
        Layout = ModLayout.ModFolder,
        Source = "Belfast Maid",
        Files = [("Belfast Maid/painting/beierfasite_2", "AssetBundles/painting/beierfasite_2")]
    };

    [Fact]
    public void AMisspelledGameFolderMakesTheModInvalidAndTheRestStillImports()
    {
        using FolderTreeBuilder tree = new FolderTreeBuilder()
            .Bundle("Jean Bart Party Dress/painting/rangbaer_3")
            .Bundle("Jean Bart Party Dress/shipyardicom/rangbaer_3")
            .Bundle("Belfast Maid/painting/beierfasite_2");

        ImportPlan plan = new ImportPlanner().Plan(tree.RootPath, TestContext.Current.CancellationToken);

        ExpectedIssue expectedIssue = new ExpectedIssue("Jean Bart Party Dress", ImportIssueKind.Invalid, ImportIssueReason.UnknownGameFolder, "shipyardicom");
        ImportPlanAssert.Matches(tree, plan, [BelfastMod], [expectedIssue]);
    }

    [Fact]
    public void AGameFolderInAnotherLetterCaseIsFine()
    {
        using FolderTreeBuilder tree = new FolderTreeBuilder()
            .Bundle("Belfast Maid/Painting/beierfasite_2");

        ImportPlan plan = new ImportPlanner().Plan(tree.RootPath, TestContext.Current.CancellationToken);

        ExpectedMod expectedMod = new ExpectedMod
        {
            Name = "Belfast Maid",
            Category = "skin",
            SubCategory = "static",
            Layout = ModLayout.ModFolder,
            Source = "Belfast Maid",
            Files = [("Belfast Maid/Painting/beierfasite_2", "AssetBundles/painting/beierfasite_2")]
        };
        ImportPlanAssert.Matches(tree, plan, [expectedMod], []);
    }

    [Fact]
    public void AFolderInsideAGameFolderMakesTheModInvalid()
    {
        using FolderTreeBuilder tree = new FolderTreeBuilder()
            .Bundle("Jean Bart Party Dress/painting/rangbaer_3")
            .Bundle("Jean Bart Party Dress/painting/extra/rangbaer_3");

        ImportPlan plan = new ImportPlanner().Plan(tree.RootPath, TestContext.Current.CancellationToken);

        ExpectedIssue expectedIssue = new ExpectedIssue("Jean Bart Party Dress", ImportIssueKind.Invalid, ImportIssueReason.FolderInGameFolder, "painting/extra");
        ImportPlanAssert.Matches(tree, plan, [], [expectedIssue]);
    }
}
