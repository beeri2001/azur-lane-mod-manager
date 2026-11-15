using AzurLaneModManager.Importing.Models.Planning;
using AzurLaneModManager.Importing.Planning;
using AzurLaneModManager.Importing.Tests.Support;
using AzurLaneModManager.Tests.Support.ShipsAndCharacters;

namespace AzurLaneModManager.Importing.Tests.Layouts;

/// <summary>
/// Scenarios 14 to 17 of the importer design: files and directories that are not part of a mod.
/// </summary>
public sealed class NotPartOfAModTests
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

    [Fact]
    public void ADirectoryWithoutBundlesInAGameDirectoryIsReportedAndTheModStillImports()
    {
        using DirectoryTreeBuilder tree = new DirectoryTreeBuilder()
            .Bundle("Chapayev Default/painting/qiabayefu")
            .Bundle("Chapayev Default/paintingface/qiabayefu")
            .Image("Chapayev Default/paintingface/Texture2D/1.png")
            .Image("Chapayev Default/paintingface/Texture2D/2.png")
            .Image("Chapayev Default/paintingface/Texture2D/3.png")
            .Image("Chapayev Default/paintingface/Texture2D/4.png")
            .Image("Chapayev Default/paintingface/Texture2D/5.png")
            .Image("Chapayev Default/paintingface/Texture2D/6.png");

        ImportPlan plan = new ImportPlanner().Plan(tree.RootPath, TestShipsAndCharacters.Index, null, TestContext.Current.CancellationToken);

        ExpectedMod expectedMod = new ExpectedMod
        {
            Name = "Chapayev Default",
            Category = "skin",
            SubCategory = "static",
            ShipOrCharacterIds = [TestShips.Chapayev],
            Layout = ModLayout.ModDirectory,
            Source = "Chapayev Default",
            Files =
            [
                ("Chapayev Default/painting/qiabayefu", "AssetBundles/painting/qiabayefu"),
                ("Chapayev Default/paintingface/qiabayefu", "AssetBundles/paintingface/qiabayefu")
            ]
        };
        ExpectedIssue expectedIssue = new ExpectedIssue("Chapayev Default/paintingface/Texture2D", ImportIssueKind.NotRecognized, ImportIssueReason.NoBundles);
        ImportPlanAssert.Matches(tree, plan, [expectedMod], [expectedIssue]);
    }

    [Fact]
    public void ANoteInsideAGameDirectoryIsIgnored()
    {
        using DirectoryTreeBuilder tree = new DirectoryTreeBuilder()
            .Bundle("Belfast Maid/painting/beierfasite_2")
            .Text("Belfast Maid/painting/readme.txt");

        ImportPlan plan = new ImportPlanner().Plan(tree.RootPath, TestShipsAndCharacters.Index, null, TestContext.Current.CancellationToken);

        ExpectedIssue expectedIssue = new ExpectedIssue("Belfast Maid/painting/readme.txt", ImportIssueKind.Ignored, ImportIssueReason.Note);
        ImportPlanAssert.Matches(tree, plan, [BelfastMod], [expectedIssue]);
    }

    [Fact]
    public void AScreenshotInsideAGameDirectoryIsIgnored()
    {
        using DirectoryTreeBuilder tree = new DirectoryTreeBuilder()
            .Bundle("Belfast Maid/painting/beierfasite_2")
            .Image("Belfast Maid/shipyardicon/x-CAB-1a2b3c4d5e6f.png");

        ImportPlan plan = new ImportPlanner().Plan(tree.RootPath, TestShipsAndCharacters.Index, null, TestContext.Current.CancellationToken);

        ExpectedIssue expectedIssue = new ExpectedIssue("Belfast Maid/shipyardicon/x-CAB-1a2b3c4d5e6f.png", ImportIssueKind.Ignored, ImportIssueReason.ImageInGameDirectory);
        ImportPlanAssert.Matches(tree, plan, [BelfastMod], [expectedIssue]);
    }

    [Fact]
    public void AnArchiveIsReportedAsNotReadAndTheModStillImports()
    {
        using DirectoryTreeBuilder tree = new DirectoryTreeBuilder()
            .Bundle("Belfast Maid/painting/beierfasite_2")
            .File("Belfast Maid/extras.rar");

        ImportPlan plan = new ImportPlanner().Plan(tree.RootPath, TestShipsAndCharacters.Index, null, TestContext.Current.CancellationToken);

        ExpectedIssue expectedIssue = new ExpectedIssue("Belfast Maid/extras.rar", ImportIssueKind.NotRecognized, ImportIssueReason.Archive);
        ImportPlanAssert.Matches(tree, plan, [BelfastMod], [expectedIssue]);
    }

    [Fact]
    public void AFileOfAnUnknownKindIsNotRecognizedAndTheModStillImports()
    {
        using DirectoryTreeBuilder tree = new DirectoryTreeBuilder()
            .Bundle("Belfast Maid/painting/beierfasite_2")
            .File("Belfast Maid/shipyardicon/beierfasite_2.dat");

        ImportPlan plan = new ImportPlanner().Plan(tree.RootPath, TestShipsAndCharacters.Index, null, TestContext.Current.CancellationToken);

        ExpectedIssue expectedIssue = new ExpectedIssue("Belfast Maid/shipyardicon/beierfasite_2.dat", ImportIssueKind.NotRecognized, ImportIssueReason.UnknownFileKind);
        ImportPlanAssert.Matches(tree, plan, [BelfastMod], [expectedIssue]);
    }

    // Some mods give a bundle an extension (".ys"); what is inside says it is a bundle all the same.
    [Fact]
    public void ABundleWithAnExtensionIsPartOfTheMod()
    {
        using DirectoryTreeBuilder tree = new DirectoryTreeBuilder()
            .Bundle("Belfast Maid/painting/beierfasite_2")
            .Bundle("Belfast Maid/shipyardicon/beierfasite_2.ys", "shipyardicon/beierfasite_2");

        ImportPlan plan = new ImportPlanner().Plan(tree.RootPath, TestShipsAndCharacters.Index, null, TestContext.Current.CancellationToken);

        ExpectedMod expectedMod = new ExpectedMod
        {
            Name = "Belfast Maid",
            Category = "skin",
            SubCategory = "static",
            ShipOrCharacterIds = [TestShips.Belfast],
            Layout = ModLayout.ModDirectory,
            Source = "Belfast Maid",
            Files =
            [
                ("Belfast Maid/painting/beierfasite_2", "AssetBundles/painting/beierfasite_2"),
                ("Belfast Maid/shipyardicon/beierfasite_2.ys", "AssetBundles/shipyardicon/beierfasite_2")
            ],
            NamedOtherwise = ["Belfast Maid/shipyardicon/beierfasite_2.ys"]
        };
        ImportPlanAssert.Matches(tree, plan, [expectedMod], []);
    }

    [Fact]
    public void AModDirectoryLeftWithoutBundlesGetsOneIssueInsteadOfBecomingAMod()
    {
        using DirectoryTreeBuilder tree = new DirectoryTreeBuilder()
            .File("Only Ys/shipyardicon/x.ys");

        ImportPlan plan = new ImportPlanner().Plan(tree.RootPath, TestShipsAndCharacters.Index, null, TestContext.Current.CancellationToken);

        ExpectedIssue expectedIssue = new ExpectedIssue("Only Ys", ImportIssueKind.NotRecognized, ImportIssueReason.NoBundles);
        ImportPlanAssert.Matches(tree, plan, [], [expectedIssue]);
    }

    [Fact]
    public void ADirectoryWithOnlyImagesGivesNoModAndOneIssue()
    {
        using DirectoryTreeBuilder tree = new DirectoryTreeBuilder()
            .Image("Navi Sprites/1.png")
            .Image("Navi Sprites/2.png");

        ImportPlan plan = new ImportPlanner().Plan(tree.RootPath, TestShipsAndCharacters.Index, null, TestContext.Current.CancellationToken);

        ExpectedIssue expectedIssue = new ExpectedIssue("Navi Sprites", ImportIssueKind.NotRecognized, ImportIssueReason.NoBundles);
        ImportPlanAssert.Matches(tree, plan, [], [expectedIssue]);
    }
}
