using AzurLaneModManager.Importing.Models.Planning;
using AzurLaneModManager.Importing.Planning;
using AzurLaneModManager.Importing.Tests.Support;
using AzurLaneModManager.Tests.Support.ShipsAndCharacters;

namespace AzurLaneModManager.Importing.Tests.Layouts;

/// <summary>
/// Scenarios 24 and 25 of the importer design: mod-packs sorted per game directory, where one skin's bundles are spread over several game directories.
/// </summary>
public sealed class PerGameDirectoryModPackTests
{
    private static readonly string[] GameDirectories = ["live2d", "paintingface", "shipyardicon"];

    [Fact]
    public void ADirectoryOfGameDirectoriesWithOneSkinIsOneMod()
    {
        using DirectoryTreeBuilder tree = BuildSkins("Amagi Pack", "tiancheng_cv_2");

        ImportPlan plan = new ImportPlanner().Plan(tree.RootPath, TestShipsAndCharacters.Index, null, TestContext.Current.CancellationToken);

        ExpectedMod expectedMod = new ExpectedMod
        {
            Name = "Amagi Pack",
            Category = "skin",
            SubCategory = "live2d",
            ShipOrCharacterIds = [TestShips.AmagiCv],
            Layout = ModLayout.ModDirectory,
            Source = "Amagi Pack",
            Files = BuildFiles("Amagi Pack", "tiancheng_cv_2")
        };
        ImportPlanAssert.Matches(tree, plan, [expectedMod], []);
    }

    [Fact]
    public void ADirectoryOfGameDirectoriesWithTwoSkinsGivesAModPerSkinWithItsBundlesFromEveryGameDirectory()
    {
        using DirectoryTreeBuilder tree = BuildSkins("Pack", "tiancheng_cv_2", "shi_2");

        ImportPlan plan = new ImportPlanner().Plan(tree.RootPath, TestShipsAndCharacters.Index, null, TestContext.Current.CancellationToken);

        ExpectedMod[] expectedMods =
        [
            BuildSplitMod("tiancheng_cv_2", "Amagi(CV) - tiancheng_cv_2", TestShips.AmagiCv, ModLayout.MergedDump, "Pack"),
            BuildSplitMod("shi_2", "Lion - shi_2", TestShips.Lion, ModLayout.MergedDump, "Pack")
        ];
        ImportPlanAssert.Matches(tree, plan, expectedMods, []);
    }

    [Fact]
    public void GameDirectoriesNextToAModDirectoryAreTakenTogetherAndSplitPerSkin()
    {
        using DirectoryTreeBuilder tree = BuildSkins(".", "tiancheng_cv_2", "shi_2")
            .Bundle("Belfast Maid/painting/beierfasite_2");

        ImportPlan plan = new ImportPlanner().Plan(tree.RootPath, TestShipsAndCharacters.Index, null, TestContext.Current.CancellationToken);

        ExpectedMod[] expectedMods =
        [
            BuildSplitMod("tiancheng_cv_2", "Amagi(CV) - tiancheng_cv_2", TestShips.AmagiCv, ModLayout.LooseGameDirectory, "."),
            BuildSplitMod("shi_2", "Lion - shi_2", TestShips.Lion, ModLayout.LooseGameDirectory, "."),
            new ExpectedMod
            {
                Name = "Belfast Maid",
                Category = "skin",
                SubCategory = "static",
                ShipOrCharacterIds = [TestShips.Belfast],
                Layout = ModLayout.ModDirectory,
                Source = "Belfast Maid",
                Files = [("Belfast Maid/painting/beierfasite_2", "AssetBundles/painting/beierfasite_2")]
            }
        ];
        ImportPlanAssert.Matches(tree, plan, expectedMods, []);
    }

    // A tree with a bundle of each skin in each of the game directories, under the given directory ("." for the root).
    private static DirectoryTreeBuilder BuildSkins(string directory, params string[] bundleNames)
    {
        DirectoryTreeBuilder tree = new DirectoryTreeBuilder();

        foreach (string bundleName in bundleNames)
        {
            foreach (string gameDirectory in GameDirectories)
                tree.Bundle(GetSourcePath(directory, gameDirectory, bundleName));
        }

        return tree;
    }

    private static ExpectedMod BuildSplitMod(string bundleName, string name, int shipId, ModLayout layout, string directory) =>
        new ExpectedMod
        {
            Name = name,
            Category = "skin",
            SubCategory = "live2d",
            ShipOrCharacterIds = [shipId],
            Layout = layout,
            Source = directory,
            ManualReviewReasons = [ManualReviewReason.SplitFromDump],
            Files = BuildFiles(directory, bundleName)
        };

    private static List<(string Source, string? Target)> BuildFiles(string directory, string bundleName)
    {
        IEnumerable<(string Source, string? Target)> fileQuery =
            from gameDirectory in GameDirectories
            select (GetSourcePath(directory, gameDirectory, bundleName), $"AssetBundles/{gameDirectory}/{bundleName}");

        return fileQuery.ToList();
    }

    private static string GetSourcePath(string directory, string gameDirectory, string bundleName) =>
        directory == "." ? $"{gameDirectory}/{bundleName}" : $"{directory}/{gameDirectory}/{bundleName}";
}
