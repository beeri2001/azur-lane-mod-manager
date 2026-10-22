using AzurLaneModManager.Importing.Models.Planning;
using AzurLaneModManager.Importing.Planning;
using AzurLaneModManager.Importing.Tests.Support;

namespace AzurLaneModManager.Importing.Tests;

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
        Layout = ModLayout.ModDirectory,
        Source = "Belfast Maid",
        Files = [("Belfast Maid/painting/beierfasite_2", "AssetBundles/painting/beierfasite_2")]
    };

    [Fact]
    public void AMisspelledGameDirectoryMakesTheModInvalidAndTheRestStillImports()
    {
        using DirectoryTreeBuilder tree = new DirectoryTreeBuilder()
            .Bundle("Jean Bart Party Dress/painting/rangbaer_3")
            .Bundle("Jean Bart Party Dress/shipyardicom/rangbaer_3", "shipyardicon/rangbaer_3")
            .Bundle("Belfast Maid/painting/beierfasite_2");

        ImportPlan plan = new ImportPlanner().Plan(tree.RootPath, TestContext.Current.CancellationToken);

        ExpectedIssue expectedIssue = new ExpectedIssue("Jean Bart Party Dress", ImportIssueKind.Invalid, ImportIssueReason.UnknownGameDirectory, "shipyardicom");
        ImportPlanAssert.Matches(tree, plan, [BelfastMod], [expectedIssue]);
    }

    [Fact]
    public void AGameDirectoryInAnotherLetterCaseIsFine()
    {
        using DirectoryTreeBuilder tree = new DirectoryTreeBuilder()
            .Bundle("Belfast Maid/Painting/beierfasite_2");

        ImportPlan plan = new ImportPlanner().Plan(tree.RootPath, TestContext.Current.CancellationToken);

        ExpectedMod expectedMod = new ExpectedMod
        {
            Name = "Belfast Maid",
            Category = "skin",
            SubCategory = "static",
            Layout = ModLayout.ModDirectory,
            Source = "Belfast Maid",
            Files = [("Belfast Maid/Painting/beierfasite_2", "AssetBundles/painting/beierfasite_2")]
        };
        ImportPlanAssert.Matches(tree, plan, [expectedMod], []);
    }

    [Fact]
    public void ADirectoryWithBundlesInsideAGameDirectoryMakesTheModInvalid()
    {
        using DirectoryTreeBuilder tree = new DirectoryTreeBuilder()
            .Bundle("Jean Bart Party Dress/painting/rangbaer_3")
            .Bundle("Jean Bart Party Dress/painting/extra/rangbaer_3");

        ImportPlan plan = new ImportPlanner().Plan(tree.RootPath, TestContext.Current.CancellationToken);

        ExpectedIssue expectedIssue = new ExpectedIssue("Jean Bart Party Dress", ImportIssueKind.Invalid, ImportIssueReason.DirectoryInGameDirectory, "painting/extra");
        ImportPlanAssert.Matches(tree, plan, [], [expectedIssue]);
    }
}
