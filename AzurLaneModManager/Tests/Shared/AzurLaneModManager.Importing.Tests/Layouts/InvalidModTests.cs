using AzurLaneModManager.Importing.Models.Planning;
using AzurLaneModManager.Importing.Planning;
using AzurLaneModManager.Importing.Tests.Support;
using AzurLaneModManager.Tests.Support.ShipsAndCharacters;

namespace AzurLaneModManager.Importing.Tests.Layouts;

/// <summary>
/// Scenarios 18 and 19 of the importer design: bundles in directories the game does not have, which were rules a mod broke until their bundles named their own game paths.
/// </summary>
public sealed class InvalidModTests
{
    private static readonly ExpectedMod BelfastMod = new ExpectedMod
    {
        Name = "Belfast Maid",
        Category = "skin",
        SubCategory = "static",
        ShipOrCharacterIds = [TestShips.Belfast],
        Layout = ModLayout.ModDirectory,
        Source = "Belfast Maid",
        Files = [("Belfast Maid/painting/beierfasite_2", "AssetBundles/painting/beierfasite_2")]
    };

    // Its bundles name their game paths, so the directory's name does not matter (user, 2026-10-29).
    [Fact]
    public void ABundleInAMisspelledGameDirectoryGoesWhereItNames()
    {
        using DirectoryTreeBuilder tree = new DirectoryTreeBuilder()
            .Bundle("Jean Bart Party Dress/painting/rangbaer_3")
            .Bundle("Jean Bart Party Dress/shipyardicom/rangbaer_3", "shipyardicon/rangbaer_3")
            .Bundle("Belfast Maid/painting/beierfasite_2");

        ImportPlan plan = new ImportPlanner().Plan(tree.RootPath, TestShipsAndCharacters.Index, null, TestContext.Current.CancellationToken);

        ExpectedMod jeanBartMod = new ExpectedMod
        {
            Name = "Jean Bart Party Dress",
            Category = "skin",
            SubCategory = "static",
            ShipOrCharacterIds = [TestShips.JeanBart],
            Layout = ModLayout.ModDirectory,
            Source = "Jean Bart Party Dress",
            Files =
            [
                ("Jean Bart Party Dress/painting/rangbaer_3", "AssetBundles/painting/rangbaer_3"),
                ("Jean Bart Party Dress/shipyardicom/rangbaer_3", "AssetBundles/shipyardicon/rangbaer_3")
            ],
            NamedOtherwise = ["Jean Bart Party Dress/shipyardicom/rangbaer_3"]
        };
        ImportPlanAssert.Matches(tree, plan, [BelfastMod, jeanBartMod], []);
    }

    // A directory of other versions next to the game directories ("old") comes first by its path, but its bundles are not where their game paths say.
    [Fact]
    public void ABundleInAnotherDirectoryGivesWayToTheOneInTheGameDirectory()
    {
        using DirectoryTreeBuilder tree = new DirectoryTreeBuilder()
            .Bundle("Belfast Maid/old/beierfasite_2", "painting/beierfasite_2")
            .Bundle("Belfast Maid/painting/beierfasite_2");

        ImportPlan plan = new ImportPlanner().Plan(tree.RootPath, TestShipsAndCharacters.Index, null, TestContext.Current.CancellationToken);

        ExpectedMod expectedMod = new ExpectedMod
        {
            Name = "Belfast Maid",
            Category = "skin",
            SubCategory = "static",
            ShipOrCharacterIds = [TestShips.Belfast],
            Layout = ModLayout.ModDirectory,
            Source = "Belfast Maid",
            ManualReviewReasons = [ManualReviewReason.FilesLeftOut],
            Files = [("Belfast Maid/painting/beierfasite_2", "AssetBundles/painting/beierfasite_2")],
            LeftOut = ["Belfast Maid/old/beierfasite_2"]
        };
        ExpectedIssue expectedIssue = new ExpectedIssue("Belfast Maid/old/beierfasite_2", ImportIssueKind.NotRecognized, ImportIssueReason.SameGamePath, "painting/beierfasite_2");
        ImportPlanAssert.Matches(tree, plan, [expectedMod], [expectedIssue]);
    }

    [Fact]
    public void AGameDirectoryInAnotherLetterCaseIsFine()
    {
        using DirectoryTreeBuilder tree = new DirectoryTreeBuilder()
            .Bundle("Belfast Maid/Painting/beierfasite_2");

        ImportPlan plan = new ImportPlanner().Plan(tree.RootPath, TestShipsAndCharacters.Index, null, TestContext.Current.CancellationToken);

        ExpectedMod expectedMod = new ExpectedMod
        {
            Name = "Belfast Maid",
            Category = "skin",
            SubCategory = "static",
            ShipOrCharacterIds = [TestShips.Belfast],
            Layout = ModLayout.ModDirectory,
            Source = "Belfast Maid",
            Files = [("Belfast Maid/Painting/beierfasite_2", "AssetBundles/painting/beierfasite_2")]
        };
        ImportPlanAssert.Matches(tree, plan, [expectedMod], []);
    }

    // Its bundles name their game paths, so the directory they are in does not matter (user, 2026-10-29); a copy in it gives way to the bundle in the game directory.
    [Fact]
    public void ABundleInADirectoryInsideAGameDirectoryGoesWhereItNames()
    {
        using DirectoryTreeBuilder tree = new DirectoryTreeBuilder()
            .Bundle("Jean Bart Party Dress/painting/rangbaer_3")
            .Bundle("Jean Bart Party Dress/painting/extra/rangbaer_3")
            .Bundle("Jean Bart Party Dress/painting/extra/rangbaer_3_n");

        ImportPlan plan = new ImportPlanner().Plan(tree.RootPath, TestShipsAndCharacters.Index, null, TestContext.Current.CancellationToken);

        ExpectedMod expectedMod = new ExpectedMod
        {
            Name = "Jean Bart Party Dress",
            Category = "skin",
            SubCategory = "static",
            ShipOrCharacterIds = [TestShips.JeanBart],
            Layout = ModLayout.ModDirectory,
            Source = "Jean Bart Party Dress",
            ManualReviewReasons = [ManualReviewReason.FilesLeftOut],
            Files =
            [
                ("Jean Bart Party Dress/painting/rangbaer_3", "AssetBundles/painting/rangbaer_3"),
                ("Jean Bart Party Dress/painting/extra/rangbaer_3_n", "AssetBundles/painting/rangbaer_3_n")
            ],
            NamedOtherwise = ["Jean Bart Party Dress/painting/extra/rangbaer_3_n"],
            LeftOut = ["Jean Bart Party Dress/painting/extra/rangbaer_3"]
        };
        ExpectedIssue expectedIssue = new ExpectedIssue("Jean Bart Party Dress/painting/extra/rangbaer_3", ImportIssueKind.NotRecognized, ImportIssueReason.SameGamePath, "painting/rangbaer_3");
        ImportPlanAssert.Matches(tree, plan, [expectedMod], [expectedIssue]);
    }
}
