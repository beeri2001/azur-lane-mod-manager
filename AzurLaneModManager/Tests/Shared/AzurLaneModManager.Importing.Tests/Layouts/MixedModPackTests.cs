using AzurLaneModManager.Importing.Models.Planning;
using AzurLaneModManager.Importing.Planning;
using AzurLaneModManager.Importing.Tests.Support;
using AzurLaneModManager.Tests.Support.Importing;
using AzurLaneModManager.Tests.Support.ShipsAndCharacters;

namespace AzurLaneModManager.Importing.Tests.Layouts;

/// <summary>
/// Scenario 8 of the importer design: one mod-pack mixing every layout.
/// </summary>
public sealed class MixedModPackTests
{
    [Fact]
    public void EveryPartOfAMixedModPackGivesWhatItsOwnScenarioGives()
    {
        using DirectoryTreeBuilder tree = BuildMixedModPack();

        ImportPlan plan = TestImportPlanner.Create().Plan(tree.RootPath, null, TestContext.Current.CancellationToken);

        ExpectedMod[] expectedMods =
        [
            new ExpectedMod
            {
                Name = "Amagi(CV) - tiancheng_cv_2",
                Category = "skin",
                SubCategory = "live2d",
                ShipOrCharacterIds = [TestShips.AmagiCv],
                Layout = ModLayout.LooseGameDirectory,
                Source = ".",
                ManualReviewReasons = [ManualReviewReason.SplitFromDump],
                Files = [("live2d/tiancheng_cv_2", "AssetBundles/live2d/tiancheng_cv_2")]
            },
            new ExpectedMod
            {
                Name = "Lion - shi_2",
                Category = "skin",
                SubCategory = "live2d",
                ShipOrCharacterIds = [TestShips.Lion],
                Layout = ModLayout.LooseGameDirectory,
                Source = ".",
                ManualReviewReasons = [ManualReviewReason.SplitFromDump],
                Files = [("live2d/shi_2", "AssetBundles/live2d/shi_2")]
            },
            new ExpectedMod
            {
                Name = "beianpudunii_2",
                Category = "skin",
                SubCategory = "static",
                ShipOrCharacterIds = [TestShips.NorthamptonII],
                Layout = ModLayout.LooseBundle,
                Source = ".",
                Files = [("beianpudunii_2", "AssetBundles/painting/beianpudunii_2")]
            },
            new ExpectedMod
            {
                Name = "Belfast Maid",
                Category = "skin",
                SubCategory = "static",
                ShipOrCharacterIds = [TestShips.Belfast],
                Layout = ModLayout.ModDirectory,
                Source = "Belfast Maid",
                Preview = "Belfast Maid/p.png",
                Files = [("Belfast Maid/painting/beierfasite_2", "AssetBundles/painting/beierfasite_2")]
            },
            new ExpectedMod
            {
                Name = "Massachusetts Party Dress (v1)",
                Category = "skin",
                SubCategory = "static",
                ShipOrCharacterIds = [TestShips.Massachusetts],
                Layout = ModLayout.Variant,
                Source = "Massachusetts Party Dress/v1",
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
                Files = [("Massachusetts Party Dress/v2/painting/masazhusai_3", "AssetBundles/painting/masazhusai_3")]
            },
            new ExpectedMod
            {
                Name = "Cheshire Party",
                Category = "skin",
                SubCategory = "static",
                ShipOrCharacterIds = [TestShips.Cheshire],
                Layout = ModLayout.ModDirectory,
                Source = "More/Cheshire Party",
                Files = [("More/Cheshire Party/painting/chaijun_3", "AssetBundles/painting/chaijun_3")]
            }
        ];
        ExpectedIssue expectedIssue = new ExpectedIssue("Read me.txt", ImportIssueKind.Ignored, ImportIssueReason.Note);
        ImportPlanAssert.Matches(tree, plan, expectedMods, [expectedIssue]);
    }

    /// <summary>
    /// A mod directory, a mod with variants, a loose game directory with two skins, a loose bundle, a nested mod-pack and a readme, all in the tree's root.
    /// </summary>
    internal static DirectoryTreeBuilder BuildMixedModPack() =>
        new DirectoryTreeBuilder()
            .Bundle("Belfast Maid/painting/beierfasite_2")
            .Image("Belfast Maid/p.png")
            .Bundle("Massachusetts Party Dress/v1/painting/masazhusai_3")
            .Bundle("Massachusetts Party Dress/v2/painting/masazhusai_3")
            .Bundle("live2d/tiancheng_cv_2")
            .Bundle("live2d/shi_2")
            .Bundle("beianpudunii_2", "painting/beianpudunii_2")
            .Bundle("More/Cheshire Party/painting/chaijun_3")
            .Text("Read me.txt");
}
