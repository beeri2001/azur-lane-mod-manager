using AzurLaneModManager.Importing.Models.Planning;
using AzurLaneModManager.Importing.Planning;
using AzurLaneModManager.Importing.Tests.Support;
using AzurLaneModManager.Tests.Support.Importing;
using AzurLaneModManager.Tests.Support.ShipsAndCharacters;

namespace AzurLaneModManager.Importing.Tests.Layouts;

/// <summary>
/// Scenarios 9 and 10 of the importer design: a mod with variants.
/// </summary>
public sealed class VariantTests
{
    [Fact]
    public void EachVariantBecomesAModWithItsOwnPreview()
    {
        using DirectoryTreeBuilder tree = new DirectoryTreeBuilder()
            .Bundle("Massachusetts Party Dress/v1/painting/masazhusai_3")
            .Image("Massachusetts Party Dress/v1/masazhusai_3_rw-pic.png")
            .Bundle("Massachusetts Party Dress/v2/painting/masazhusai_3")
            .Image("Massachusetts Party Dress/v2/masazhusai_3-pic.png")
            .Image("Massachusetts Party Dress/cover.png");

        ImportPlan plan = TestImportPlanner.Create().Plan(tree.RootPath, null, TestContext.Current.CancellationToken);

        ExpectedMod[] expectedMods =
        [
            new ExpectedMod
            {
                Name = "Massachusetts Party Dress (v1)",
                Category = "skin",
                SubCategory = "static",
                ShipOrCharacterIds = [TestShips.Massachusetts],
                Layout = ModLayout.Variant,
                Source = "Massachusetts Party Dress/v1",
                Preview = "Massachusetts Party Dress/v1/masazhusai_3_rw-pic.png",
                Files = [("Massachusetts Party Dress/v1/painting/masazhusai_3", "AssetBundles/painting/masazhusai_3")]
            },
            new ExpectedMod
            {
                Name = "Massachusetts Party Dress (v2)",
                Category = "skin",
                SubCategory = "static",
                ShipOrCharacterIds = [TestShips.Massachusetts],
                Layout = ModLayout.Variant,
                Source = "Massachusetts Party Dress/v2",
                Preview = "Massachusetts Party Dress/v2/masazhusai_3-pic.png",
                Files = [("Massachusetts Party Dress/v2/painting/masazhusai_3", "AssetBundles/painting/masazhusai_3")]
            }
        ];
        // To look at later (see the open points of the importer design): whether the unused root image is right as a non-primary preview.
        ExpectedIssue expectedIssue = new ExpectedIssue("Massachusetts Party Dress/cover.png", ImportIssueKind.Ignored, ImportIssueReason.NonPrimaryPreview);
        ImportPlanAssert.Matches(tree, plan, expectedMods, [expectedIssue]);
    }

    [Fact]
    public void GameDirectoriesNextToAVariantAreTheBaseVariantAndAVariantWithoutAnImageUsesTheModDirectorysPreview()
    {
        using DirectoryTreeBuilder tree = new DirectoryTreeBuilder()
            .Bundle("Ibuki Default/painting/yichui")
            .Bundle("Ibuki Default/shipyardicon/yichui")
            .Bundle("Ibuki Default/CNJP/painting/yichui")
            .Image("Ibuki Default/p.png");

        ImportPlan plan = TestImportPlanner.Create().Plan(tree.RootPath, null, TestContext.Current.CancellationToken);

        ExpectedMod[] expectedMods =
        [
            new ExpectedMod
            {
                Name = "Ibuki Default",
                Category = "skin",
                SubCategory = "static",
                ShipOrCharacterIds = [TestShips.Ibuki],
                Layout = ModLayout.Variant,
                Source = "Ibuki Default",
                Preview = "Ibuki Default/p.png",
                Files =
                [
                    ("Ibuki Default/painting/yichui", "AssetBundles/painting/yichui"),
                    ("Ibuki Default/shipyardicon/yichui", "AssetBundles/shipyardicon/yichui")
                ]
            },
            new ExpectedMod
            {
                Name = "Ibuki Default (CNJP)",
                Category = "skin",
                SubCategory = "static",
                ShipOrCharacterIds = [TestShips.Ibuki],
                Layout = ModLayout.Variant,
                Source = "Ibuki Default/CNJP",
                Preview = "Ibuki Default/p.png",
                Files = [("Ibuki Default/CNJP/painting/yichui", "AssetBundles/painting/yichui")]
            }
        ];
        ImportPlanAssert.Matches(tree, plan, expectedMods, []);
    }
}
