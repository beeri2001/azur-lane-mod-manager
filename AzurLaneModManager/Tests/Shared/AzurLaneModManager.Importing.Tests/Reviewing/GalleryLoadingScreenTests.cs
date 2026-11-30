using AzurLaneModManager.Importing.Models.Planning;
using AzurLaneModManager.Importing.Planning;
using AzurLaneModManager.Importing.Tests.Support;
using AzurLaneModManager.Tests.Support.Importing;

namespace AzurLaneModManager.Importing.Tests.Reviewing;

/// <summary>
/// The gallery's copy of a loading screen (gallerypic/bg_*) is a loading screen too, and its thumbnail (bg_*_t) goes with it (user, 2026-11-30): the game shows
///  the gallery's copy with its custom loading screen setting on, and a random loadingbg/bg_* with it off.
/// The gallery's other pictures are no type of mod yet.
/// </summary>
public sealed class GalleryLoadingScreenTests
{
    private const string ModDirectory = "Night Concert";

    [Fact]
    public void TheGallerysLoadingScreenAndItsThumbnailAreOneLoadingScreen()
    {
        using DirectoryTreeBuilder tree = new DirectoryTreeBuilder()
            .Bundle($"{ModDirectory}/gallerypic/bg_17", "gallerypic/bg_17")
            .Bundle($"{ModDirectory}/gallerypic/bg_17_t", "gallerypic/bg_17_t");

        ImportPlan plan = TestImportPlanner.Create().Plan(tree.RootPath, null, TestContext.Current.CancellationToken);

        ExpectedMod loadingScreen = new ExpectedMod
        {
            Name = ModDirectory,
            Category = "loading-screen",
            Layout = ModLayout.ModDirectory,
            Source = ModDirectory,
            Files =
            [
                ($"{ModDirectory}/gallerypic/bg_17", "AssetBundles/gallerypic/bg_17"),
                ($"{ModDirectory}/gallerypic/bg_17_t", "AssetBundles/gallerypic/bg_17_t")
            ]
        };
        ImportPlanAssert.Matches(tree, plan, [loadingScreen], []);
    }

    [Fact]
    public void ALoadingScreenWithTheGallerysCopyIsOneLoadingScreen()
    {
        using DirectoryTreeBuilder tree = new DirectoryTreeBuilder()
            .Bundle($"{ModDirectory}/loadingbg/bg_10", "loadingbg/bg_10")
            .Bundle($"{ModDirectory}/gallerypic/bg_10", "gallerypic/bg_10")
            .Bundle($"{ModDirectory}/gallerypic/bg_10_t", "gallerypic/bg_10_t");

        ImportPlan plan = TestImportPlanner.Create().Plan(tree.RootPath, null, TestContext.Current.CancellationToken);

        ExpectedMod loadingScreen = new ExpectedMod
        {
            Name = ModDirectory,
            Category = "loading-screen",
            Layout = ModLayout.ModDirectory,
            Source = ModDirectory,
            Files =
            [
                ($"{ModDirectory}/gallerypic/bg_10", "AssetBundles/gallerypic/bg_10"),
                ($"{ModDirectory}/gallerypic/bg_10_t", "AssetBundles/gallerypic/bg_10_t"),
                ($"{ModDirectory}/loadingbg/bg_10", "AssetBundles/loadingbg/bg_10")
            ]
        };
        ImportPlanAssert.Matches(tree, plan, [loadingScreen], []);
    }

    // Each picture is a mod, with its thumbnail.
    [Fact]
    public void ADumpOfTheGallerysLoadingScreensIsSplitPerPicture()
    {
        const string dumpDirectory = "gallery dump";
        using DirectoryTreeBuilder tree = new DirectoryTreeBuilder()
            .Bundle($"{dumpDirectory}/gallerypic/bg_17", "gallerypic/bg_17")
            .Bundle($"{dumpDirectory}/gallerypic/bg_17_t", "gallerypic/bg_17_t")
            .Bundle($"{dumpDirectory}/gallerypic/bg_18", "gallerypic/bg_18");

        ImportPlan plan = TestImportPlanner.Create().Plan(tree.RootPath, null, TestContext.Current.CancellationToken);

        ExpectedMod[] expectedMods =
        [
            new ExpectedMod
            {
                Name = "bg_17",
                Category = "loading-screen",
                Layout = ModLayout.MergedDump,
                Source = dumpDirectory,
                ManualReviewReasons = [ManualReviewReason.SplitFromDump],
                Files =
                [
                    ($"{dumpDirectory}/gallerypic/bg_17", "AssetBundles/gallerypic/bg_17"),
                    ($"{dumpDirectory}/gallerypic/bg_17_t", "AssetBundles/gallerypic/bg_17_t")
                ]
            },
            new ExpectedMod
            {
                Name = "bg_18",
                Category = "loading-screen",
                Layout = ModLayout.MergedDump,
                Source = dumpDirectory,
                ManualReviewReasons = [ManualReviewReason.SplitFromDump],
                Files = [($"{dumpDirectory}/gallerypic/bg_18", "AssetBundles/gallerypic/bg_18")]
            }
        ];
        ImportPlanAssert.Matches(tree, plan, expectedMods, []);
    }

    [Fact]
    public void AnyOtherPictureOfTheGalleryIsNotProposed()
    {
        using DirectoryTreeBuilder tree = new DirectoryTreeBuilder()
            .Bundle($"{ModDirectory}/gallerypic/gallerypic12", "gallerypic/gallerypic12");

        ImportPlan plan = TestImportPlanner.Create().Plan(tree.RootPath, null, TestContext.Current.CancellationToken);

        ExpectedIssue issue = new ExpectedIssue($"{ModDirectory}/gallerypic/gallerypic12", ImportIssueKind.NotRecognized, ImportIssueReason.UnsupportedKind, "gallerypic/gallerypic12");
        ImportPlanAssert.Matches(tree, plan, [], [issue]);
    }
}
