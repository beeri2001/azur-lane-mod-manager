using AzurLaneModManager.Importing.Models.Planning;
using AzurLaneModManager.Importing.Planning;
using AzurLaneModManager.Importing.Tests.Support;
using AzurLaneModManager.Tests.Support.ShipsAndCharacters;

namespace AzurLaneModManager.Importing.Tests.Layouts;

/// <summary>
/// Scenarios 11 and 12 of the importer design: loose game directories and merged dumps, split into a mod per skin.
/// </summary>
public sealed class DumpTests
{
    // A regular mod next to the loose game directory, so the directory holding them is a mod-pack, not a mod directory.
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
    public void LooseGameDirectoriesWithExtraWordsAreSplitPerSkin()
    {
        using DirectoryTreeBuilder tree = new DirectoryTreeBuilder()
            .Bundle("spinepainting -New5/jianye_5")
            .Bundle("spinepainting -New5/jianye_5_res")
            .Bundle("loadingbg (don't know)/login");

        ImportPlan plan = new ImportPlanner().Plan(tree.RootPath, TestShipsAndCharacters.Index, null, TestContext.Current.CancellationToken);

        ExpectedMod[] expectedMods =
        [
            new ExpectedMod
            {
                Name = "Kashino - jianye_5",
                Category = "skin",
                SubCategory = "dynamic",
                ShipOrCharacterIds = [TestShips.Kashino],
                Layout = ModLayout.LooseGameDirectory,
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
                Layout = ModLayout.LooseGameDirectory,
                Source = ".",
                ManualReviewReasons = [ManualReviewReason.SplitFromDump],
                Files = [("loadingbg (don't know)/login", "AssetBundles/loadingbg/login")]
            }
        ];
        ImportPlanAssert.Matches(tree, plan, expectedMods, []);
    }

    [Fact]
    public void ADirectoryWithoutBundlesInALooseGameDirectoryIsReportedAndTheBundlesStillImport()
    {
        using DirectoryTreeBuilder tree = new DirectoryTreeBuilder()
            .Bundle("live2d/tiancheng_cv_2")
            .Image("live2d/Texture2D/1.png")
            .Bundle("Belfast Maid/painting/beierfasite_2");

        ImportPlan plan = new ImportPlanner().Plan(tree.RootPath, TestShipsAndCharacters.Index, null, TestContext.Current.CancellationToken);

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
            BelfastMod
        ];
        ExpectedIssue expectedIssue = new ExpectedIssue("live2d/Texture2D", ImportIssueKind.NotRecognized, ImportIssueReason.NoBundles);
        ImportPlanAssert.Matches(tree, plan, expectedMods, [expectedIssue]);
    }

    // Its bundles name their game paths, so the directory they are in does not matter (user, 2026-10-29).
    [Fact]
    public void ABundleInADirectoryInsideALooseGameDirectoryGoesWhereItNames()
    {
        using DirectoryTreeBuilder tree = new DirectoryTreeBuilder()
            .Bundle("live2d/tiancheng_cv_2")
            .Bundle("live2d/extra/shi_2")
            .Bundle("Belfast Maid/painting/beierfasite_2");

        ImportPlan plan = new ImportPlanner().Plan(tree.RootPath, TestShipsAndCharacters.Index, null, TestContext.Current.CancellationToken);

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
                Files = [("live2d/extra/shi_2", "AssetBundles/live2d/shi_2")],
                NamedOtherwise = ["live2d/extra/shi_2"]
            },
            BelfastMod
        ];
        ImportPlanAssert.Matches(tree, plan, expectedMods, []);
    }

    [Fact]
    public void AMergedDumpIsSplitPerSkinWithTheAnimationOfEachSkinsOwnBundles()
    {
        const string dumpDirectory = "everything [live2d] [dynamic]";
        using DirectoryTreeBuilder tree = new DirectoryTreeBuilder()
            .Bundle($"{dumpDirectory}/painting/aerbien_4")
            .Bundle($"{dumpDirectory}/painting/aerbien_4_n")
            .Bundle($"{dumpDirectory}/painting/aerbien_4_tex")
            .Bundle($"{dumpDirectory}/painting/shi_2")
            .Bundle($"{dumpDirectory}/painting/shi_2_rw_tex")
            .Bundle($"{dumpDirectory}/live2d/shi_2")
            .Bundle($"{dumpDirectory}/loadingbg/login_0227");

        ImportPlan plan = new ImportPlanner().Plan(tree.RootPath, TestShipsAndCharacters.Index, null, TestContext.Current.CancellationToken);

        ExpectedMod[] expectedMods =
        [
            new ExpectedMod
            {
                Name = "Albion - aerbien_4",
                Category = "skin",
                SubCategory = "static",
                ShipOrCharacterIds = [TestShips.Albion],
                Layout = ModLayout.MergedDump,
                Source = dumpDirectory,
                ManualReviewReasons = [ManualReviewReason.SplitFromDump],
                Files =
                [
                    ($"{dumpDirectory}/painting/aerbien_4", "AssetBundles/painting/aerbien_4"),
                    ($"{dumpDirectory}/painting/aerbien_4_n", "AssetBundles/painting/aerbien_4_n"),
                    ($"{dumpDirectory}/painting/aerbien_4_tex", "AssetBundles/painting/aerbien_4_tex")
                ]
            },
            new ExpectedMod
            {
                Name = "Lion - shi_2",
                Category = "skin",
                SubCategory = "live2d",
                ShipOrCharacterIds = [TestShips.Lion],
                Layout = ModLayout.MergedDump,
                Source = dumpDirectory,
                ManualReviewReasons = [ManualReviewReason.SplitFromDump],
                Files =
                [
                    ($"{dumpDirectory}/live2d/shi_2", "AssetBundles/live2d/shi_2"),
                    ($"{dumpDirectory}/painting/shi_2", "AssetBundles/painting/shi_2"),
                    ($"{dumpDirectory}/painting/shi_2_rw_tex", "AssetBundles/painting/shi_2_rw_tex")
                ]
            },
            new ExpectedMod
            {
                Name = "login_0227",
                Category = "login-screen",
                Layout = ModLayout.MergedDump,
                Source = dumpDirectory,
                ManualReviewReasons = [ManualReviewReason.SplitFromDump],
                Files = [($"{dumpDirectory}/loadingbg/login_0227", "AssetBundles/loadingbg/login_0227")]
            }
        ];
        ImportPlanAssert.Matches(tree, plan, expectedMods, []);
    }
}
