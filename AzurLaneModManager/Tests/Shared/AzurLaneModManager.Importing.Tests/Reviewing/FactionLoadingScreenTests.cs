using AzurLaneModManager.Importing.Models.Planning;
using AzurLaneModManager.Importing.Planning;
using AzurLaneModManager.Importing.Tests.Support;
using AzurLaneModManager.Tests.Support.Importing;

namespace AzurLaneModManager.Importing.Tests.Reviewing;

/// <summary>
/// The faction loading screens (newloading/loading_*) are a type of mod of their own (user, 2026-12-09): the game shows one while it starts, before the first tap,
///  with a faction's name, one of its ships and a background.
/// A set of them is split into one mod per faction, as the other loading screens are, so each gets its ship as its preview (user, 2026-12-09).
/// </summary>
public sealed class FactionLoadingScreenTests
{
    private const string ModDirectory = "faction_loading_screens";

    [Fact]
    public void ASetOfFactionLoadingScreensIsSplitIntoOneModPerFaction()
    {
        using DirectoryTreeBuilder tree = new DirectoryTreeBuilder()
            .Bundle($"{ModDirectory}/newloading/loading_01", "newloading/loading_01")
            .Bundle($"{ModDirectory}/newloading/loading_04", "newloading/loading_04");

        ImportPlan plan = TestImportPlanner.Create().Plan(tree.RootPath, null, TestContext.Current.CancellationToken);

        ExpectedMod[] expectedMods =
        [
            new ExpectedMod
            {
                Name = "loading_01",
                Category = "faction-loading-screen",
                Layout = ModLayout.MergedDump,
                Source = ModDirectory,
                ManualReviewReasons = [ManualReviewReason.SplitFromDump],
                Files = [($"{ModDirectory}/newloading/loading_01", "AssetBundles/newloading/loading_01")]
            },
            new ExpectedMod
            {
                Name = "loading_04",
                Category = "faction-loading-screen",
                Layout = ModLayout.MergedDump,
                Source = ModDirectory,
                ManualReviewReasons = [ManualReviewReason.SplitFromDump],
                Files = [($"{ModDirectory}/newloading/loading_04", "AssetBundles/newloading/loading_04")]
            }
        ];
        ImportPlanAssert.Matches(tree, plan, expectedMods, []);
    }

    [Fact]
    public void OneFactionLoadingScreenInAModDirectoryIsOneMod()
    {
        using DirectoryTreeBuilder tree = new DirectoryTreeBuilder()
            .Bundle($"{ModDirectory}/newloading/loading_04", "newloading/loading_04");

        ImportPlan plan = TestImportPlanner.Create().Plan(tree.RootPath, null, TestContext.Current.CancellationToken);

        ExpectedMod factionLoadingScreen = new ExpectedMod
        {
            Name = ModDirectory,
            Category = "faction-loading-screen",
            Layout = ModLayout.ModDirectory,
            Source = ModDirectory,
            Files = [($"{ModDirectory}/newloading/loading_04", "AssetBundles/newloading/loading_04")]
        };
        ImportPlanAssert.Matches(tree, plan, [factionLoadingScreen], []);
    }

    // A mod holds the files of one type only: a loading screen named like the faction loading screen stays with it until its type splits it off, and keeps the
    //  mod's name.
    [Fact]
    public void ALoadingScreenAndAFactionLoadingScreenInOneModBecomeTwoMods()
    {
        using DirectoryTreeBuilder tree = new DirectoryTreeBuilder()
            .Bundle($"{ModDirectory}/loadingbg/loading_01", "loadingbg/loading_01")
            .Bundle($"{ModDirectory}/newloading/loading_01", "newloading/loading_01");

        ImportPlan plan = TestImportPlanner.Create().Plan(tree.RootPath, null, TestContext.Current.CancellationToken);

        ExpectedMod loadingScreen = new ExpectedMod
        {
            Name = ModDirectory,
            Category = "loading-screen",
            Layout = ModLayout.ModDirectory,
            Source = ModDirectory,
            Files = [($"{ModDirectory}/loadingbg/loading_01", "AssetBundles/loadingbg/loading_01")]
        };
        ExpectedMod factionLoadingScreen = new ExpectedMod
        {
            Name = $"{ModDirectory} (faction-loading-screen)",
            Category = "faction-loading-screen",
            Layout = ModLayout.ModDirectory,
            Source = ModDirectory,
            ManualReviewReasons = [ManualReviewReason.SplitFromMixedTypeMod],
            Files = [($"{ModDirectory}/newloading/loading_01", "AssetBundles/newloading/loading_01")]
        };
        ImportPlanAssert.Matches(tree, plan, [loadingScreen, factionLoadingScreen], []);
    }
}
