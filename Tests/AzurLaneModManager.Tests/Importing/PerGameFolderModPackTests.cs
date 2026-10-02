using AzurLaneModManager.Importing.Planning;
using AzurLaneModManager.Tests.Support;

namespace AzurLaneModManager.Tests.Importing;

/// <summary>
/// Scenarios 24 and 25 of the importer design: mod-packs sorted per game folder, where one skin's bundles are spread
/// over several game folders.
/// </summary>
public sealed class PerGameFolderModPackTests
{
    private static readonly string[] GameFolders = ["live2d", "paintingface", "shipyardicon"];

    [Fact]
    public void AFolderOfGameFoldersWithOneSkinIsOneMod()
    {
        using FolderTreeBuilder tree = BuildSkins("Amagi Pack", "tiancheng_cv_2");

        ImportPlan plan = new ImportPlanner().Plan(tree.RootPath, TestContext.Current.CancellationToken);

        ExpectedMod expectedMod = new ExpectedMod
        {
            Name = "Amagi Pack",
            Category = "skin",
            SubCategory = "live2d",
            Layout = ModLayout.ModFolder,
            Source = "Amagi Pack",
            Files = BuildFiles("Amagi Pack", "tiancheng_cv_2")
        };
        ImportPlanAssert.Matches(tree, plan, [expectedMod], []);
    }

    [Fact]
    public void AFolderOfGameFoldersWithTwoSkinsGivesAModPerSkinWithItsBundlesFromEveryGameFolder()
    {
        using FolderTreeBuilder tree = BuildSkins("Pack", "tiancheng_cv_2", "shi_2");

        ImportPlan plan = new ImportPlanner().Plan(tree.RootPath, TestContext.Current.CancellationToken);

        ExpectedMod[] expectedMods =
        [
            BuildSplitMod("shi_2", ModLayout.MergedDump, "Pack"),
            BuildSplitMod("tiancheng_cv_2", ModLayout.MergedDump, "Pack")
        ];
        ImportPlanAssert.Matches(tree, plan, expectedMods, []);
    }

    [Fact]
    public void GameFoldersNextToAModFolderAreTakenTogetherAndSplitPerSkin()
    {
        using FolderTreeBuilder tree = BuildSkins(".", "tiancheng_cv_2", "shi_2")
            .Bundle("Belfast Maid/painting/beierfasite_2");

        ImportPlan plan = new ImportPlanner().Plan(tree.RootPath, TestContext.Current.CancellationToken);

        ExpectedMod[] expectedMods =
        [
            BuildSplitMod("shi_2", ModLayout.LooseGameFolder, "."),
            BuildSplitMod("tiancheng_cv_2", ModLayout.LooseGameFolder, "."),
            new ExpectedMod
            {
                Name = "Belfast Maid",
                Category = "skin",
                SubCategory = "static",
                Layout = ModLayout.ModFolder,
                Source = "Belfast Maid",
                Files = [("Belfast Maid/painting/beierfasite_2", "AssetBundles/painting/beierfasite_2")]
            }
        ];
        ImportPlanAssert.Matches(tree, plan, expectedMods, []);
    }

    // A tree with a bundle of each skin in each of the game folders, under the given folder ("." for the root).
    private static FolderTreeBuilder BuildSkins(string folder, params string[] bundleNames)
    {
        FolderTreeBuilder tree = new FolderTreeBuilder();

        foreach (string bundleName in bundleNames)
        {
            foreach (string gameFolder in GameFolders)
                tree.Bundle(GetSourcePath(folder, gameFolder, bundleName));
        }

        return tree;
    }

    private static ExpectedMod BuildSplitMod(string bundleName, ModLayout layout, string folder) =>
        new ExpectedMod
        {
            Name = bundleName,
            Category = "skin",
            SubCategory = "live2d",
            Layout = layout,
            Source = folder,
            ManualReviewReasons = [ManualReviewReason.SplitFromDump],
            Files = BuildFiles(folder, bundleName)
        };

    private static List<(string Source, string? Target)> BuildFiles(string folder, string bundleName)
    {
        IEnumerable<(string Source, string? Target)> fileQuery =
            from gameFolder in GameFolders
            select (GetSourcePath(folder, gameFolder, bundleName), $"AssetBundles/{gameFolder}/{bundleName}");

        return fileQuery.ToList();
    }

    private static string GetSourcePath(string folder, string gameFolder, string bundleName) =>
        folder == "." ? $"{gameFolder}/{bundleName}" : $"{folder}/{gameFolder}/{bundleName}";
}
