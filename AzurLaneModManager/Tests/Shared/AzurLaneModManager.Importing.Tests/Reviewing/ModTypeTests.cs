using AzurLaneModManager.Importing.Models.Planning;
using AzurLaneModManager.Importing.Planning;
using AzurLaneModManager.Importing.Tests.Support;
using AzurLaneModManager.Tests.Support.ShipsAndCharacters;

namespace AzurLaneModManager.Importing.Tests.Reviewing;

/// <summary>
/// A mod holds files of one type only (user, 2026-10-27): the importer splits files of different types found together into one proposed mod per type, and leaves
///  out a file no type claims.
/// Bundles with different base names are split into skins first (see the dump tests); these files share one, so they stay together until their type splits them.
/// </summary>
public sealed class ModTypeTests
{
    private const string ModDirectory = "Belfast Maid";

    // The skin keeps the mod's name and the preview, the others get the type added.
    [Fact]
    public void FilesOfTwoTypesInOneModDirectoryBecomeTwoMods()
    {
        using DirectoryTreeBuilder tree = new DirectoryTreeBuilder()
            .Bundle($"{ModDirectory}/painting/beierfasite_2")
            .Bundle($"{ModDirectory}/loadingbg/beierfasite_2")
            .Image($"{ModDirectory}/p.png");

        ImportPlan plan = new ImportPlanner().Plan(tree.RootPath, TestShipsAndCharacters.Index, null, TestContext.Current.CancellationToken);

        ExpectedMod skin = new ExpectedMod
        {
            Name = ModDirectory,
            Category = "skin",
            SubCategory = "static",
            ShipOrCharacterIds = [TestShips.Belfast],
            Layout = ModLayout.ModDirectory,
            Source = ModDirectory,
            Preview = $"{ModDirectory}/p.png",
            Files = [($"{ModDirectory}/painting/beierfasite_2", "AssetBundles/painting/beierfasite_2")]
        };
        ExpectedMod loadingScreen = new ExpectedMod
        {
            Name = $"{ModDirectory} (loading-screen)",
            Category = "loading-screen",
            Layout = ModLayout.ModDirectory,
            Source = ModDirectory,
            ManualReviewReasons = [ManualReviewReason.SplitFromMixedTypeMod],
            Files = [($"{ModDirectory}/loadingbg/beierfasite_2", "AssetBundles/loadingbg/beierfasite_2")]
        };
        ImportPlanAssert.Matches(tree, plan, [skin, loadingScreen], []);
    }

    [Fact]
    public void AFileNoTypeClaimsIsLeftOutOfItsModWithAnIssue()
    {
        using DirectoryTreeBuilder tree = new DirectoryTreeBuilder()
            .Bundle($"{ModDirectory}/painting/beierfasite_2")
            .Bundle($"{ModDirectory}/painting/beierfasite_2_n", "bg/beierfasite_2_n");

        ImportPlan plan = new ImportPlanner().Plan(tree.RootPath, TestShipsAndCharacters.Index, null, TestContext.Current.CancellationToken);

        ExpectedMod skin = new ExpectedMod
        {
            Name = ModDirectory,
            Category = "skin",
            SubCategory = "static",
            ShipOrCharacterIds = [TestShips.Belfast],
            Layout = ModLayout.ModDirectory,
            Source = ModDirectory,
            ManualReviewReasons = [ManualReviewReason.FilesLeftOut],
            Files = [($"{ModDirectory}/painting/beierfasite_2", "AssetBundles/painting/beierfasite_2")],
            LeftOut = [$"{ModDirectory}/painting/beierfasite_2_n"]
        };
        ExpectedIssue issue = new ExpectedIssue($"{ModDirectory}/painting/beierfasite_2_n", ImportIssueKind.NotRecognized, ImportIssueReason.UnsupportedKind, "bg/beierfasite_2_n");
        ImportPlanAssert.Matches(tree, plan, [skin], [issue]);
    }

    [Fact]
    public void AModWhoseFilesNoTypeClaimsIsNotProposed()
    {
        using DirectoryTreeBuilder tree = new DirectoryTreeBuilder()
            .Bundle($"{ModDirectory}/painting/beierfasite_2_n", "bg/beierfasite_2_n");

        ImportPlan plan = new ImportPlanner().Plan(tree.RootPath, TestShipsAndCharacters.Index, null, TestContext.Current.CancellationToken);

        ExpectedIssue issue = new ExpectedIssue($"{ModDirectory}/painting/beierfasite_2_n", ImportIssueKind.NotRecognized, ImportIssueReason.UnsupportedKind, "bg/beierfasite_2_n");
        ImportPlanAssert.Matches(tree, plan, [], [issue]);
    }
}
