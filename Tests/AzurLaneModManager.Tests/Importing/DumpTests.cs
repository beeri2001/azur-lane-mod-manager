using AzurLaneModManager.Importing.Planning;
using AzurLaneModManager.Tests.Support;

namespace AzurLaneModManager.Tests.Importing;

/// <summary>
/// Scenarios 11 and 12 of the importer design: loose game folders and merged dumps, split into a mod per skin.
/// </summary>
public sealed class DumpTests
{
    [Fact]
    public void LooseGameFoldersWithExtraWordsAreSplitPerSkin()
    {
        using FolderTreeBuilder tree = new FolderTreeBuilder()
            .Bundle("spinepainting -New5/jianye_5")
            .Bundle("spinepainting -New5/jianye_5_res")
            .Bundle("loadingbg (don't know)/login");

        ImportPlan plan = new ImportPlanner().Plan(tree.RootPath, TestContext.Current.CancellationToken);

        ExpectedMod[] expectedMods =
        [
            new ExpectedMod
            {
                Name = "jianye_5",
                Category = "skin",
                SubCategory = "dynamic",
                Layout = ModLayout.LooseGameFolder,
                Source = ".",
                ManualReviewReasons = [ManualReviewReason.SplitFromDump],
                Files =
                [
                    ("spinepainting -New5/jianye_5", "AssetBundles/spinepainting/jianye_5"),
                    ("spinepainting -New5/jianye_5_res", "AssetBundles/spinepainting/jianye_5_res")
                ]
            },
            new ExpectedMod
            {
                Name = "login",
                Category = "login-screen",
                Layout = ModLayout.LooseGameFolder,
                Source = ".",
                ManualReviewReasons = [ManualReviewReason.SplitFromDump],
                Files = [("loadingbg (don't know)/login", "AssetBundles/loadingbg/login")]
            }
        ];
        ImportPlanAssert.Matches(tree, plan, expectedMods, []);
    }

    [Fact]
    public void AMergedDumpIsSplitPerSkinWithoutTheDumpsTags()
    {
        const string dumpFolder = "everything [live2d] [dynamic]";
        using FolderTreeBuilder tree = new FolderTreeBuilder()
            .Bundle($"{dumpFolder}/painting/aerbien_4")
            .Bundle($"{dumpFolder}/painting/aerbien_4_n")
            .Bundle($"{dumpFolder}/painting/aerbien_4_tex")
            .Bundle($"{dumpFolder}/painting/shi_2")
            .Bundle($"{dumpFolder}/painting/shi_2_rw_tex")
            .Bundle($"{dumpFolder}/live2d/shi_2")
            .Bundle($"{dumpFolder}/loadingbg/login_0227");

        ImportPlan plan = new ImportPlanner().Plan(tree.RootPath, TestContext.Current.CancellationToken);

        ExpectedMod[] expectedMods =
        [
            new ExpectedMod
            {
                Name = "aerbien_4",
                Category = "skin",
                SubCategory = "static",
                Layout = ModLayout.MergedDump,
                Source = dumpFolder,
                ManualReviewReasons = [ManualReviewReason.SplitFromDump],
                Files =
                [
                    ($"{dumpFolder}/painting/aerbien_4", "AssetBundles/painting/aerbien_4"),
                    ($"{dumpFolder}/painting/aerbien_4_n", "AssetBundles/painting/aerbien_4_n"),
                    ($"{dumpFolder}/painting/aerbien_4_tex", "AssetBundles/painting/aerbien_4_tex")
                ]
            },
            new ExpectedMod
            {
                Name = "login_0227",
                Category = "login-screen",
                Layout = ModLayout.MergedDump,
                Source = dumpFolder,
                ManualReviewReasons = [ManualReviewReason.SplitFromDump],
                Files = [($"{dumpFolder}/loadingbg/login_0227", "AssetBundles/loadingbg/login_0227")]
            },
            new ExpectedMod
            {
                Name = "shi_2",
                Category = "skin",
                SubCategory = "live2d",
                Layout = ModLayout.MergedDump,
                Source = dumpFolder,
                ManualReviewReasons = [ManualReviewReason.SplitFromDump],
                Files =
                [
                    ($"{dumpFolder}/live2d/shi_2", "AssetBundles/live2d/shi_2"),
                    ($"{dumpFolder}/painting/shi_2", "AssetBundles/painting/shi_2"),
                    ($"{dumpFolder}/painting/shi_2_rw_tex", "AssetBundles/painting/shi_2_rw_tex")
                ]
            }
        ];
        ImportPlanAssert.Matches(tree, plan, expectedMods, []);
    }
}
