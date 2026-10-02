using AzurLaneModManager.Importing.Planning;
using AzurLaneModManager.Tests.Support;

namespace AzurLaneModManager.Tests.Importing;

/// <summary>
/// Scenarios 5 to 7 of the importer design: mod-packs in one layout.
/// </summary>
public sealed class ModPackTests
{
    [Fact]
    public void AModPackOfModFoldersGivesAModPerFolderAndAnIssueForAnEmptyFolder()
    {
        using FolderTreeBuilder tree = new FolderTreeBuilder()
            .Bundle("Amagi Mod [live2d]/live2d/tiancheng_cv_2")
            .Bundle("Belfast Maid/painting/beierfasite_2")
            .Bundle("Cheshire Party/painting/chaijun_3")
            .Folder("Empty");

        ImportPlan plan = new ImportPlanner().Plan(tree.RootPath, TestContext.Current.CancellationToken);

        ExpectedMod[] expectedMods =
        [
            new ExpectedMod
            {
                Name = "Amagi Mod",
                Category = "skin",
                SubCategory = "live2d",
                Tags = ["live2d"],
                Layout = ModLayout.ModFolder,
                Source = "Amagi Mod [live2d]",
                Files = [("Amagi Mod [live2d]/live2d/tiancheng_cv_2", "AssetBundles/live2d/tiancheng_cv_2")]
            },
            new ExpectedMod
            {
                Name = "Belfast Maid",
                Category = "skin",
                SubCategory = "static",
                Layout = ModLayout.ModFolder,
                Source = "Belfast Maid",
                Files = [("Belfast Maid/painting/beierfasite_2", "AssetBundles/painting/beierfasite_2")]
            },
            new ExpectedMod
            {
                Name = "Cheshire Party",
                Category = "skin",
                SubCategory = "static",
                Layout = ModLayout.ModFolder,
                Source = "Cheshire Party",
                Files = [("Cheshire Party/painting/chaijun_3", "AssetBundles/painting/chaijun_3")]
            }
        ];
        ExpectedIssue expectedIssue = new ExpectedIssue("Empty", ImportIssueKind.Ignored, ImportIssueReason.EmptyFolder);
        ImportPlanAssert.Matches(tree, plan, expectedMods, [expectedIssue]);
    }

    [Fact]
    public void AModPackInsideAModPackGivesItsModsAndIgnoresTheReadme()
    {
        using FolderTreeBuilder tree = new FolderTreeBuilder()
            .Bundle("Jan 2026/Shipgirls/Belfast Maid/painting/beierfasite_2")
            .Bundle("Jan 2026/Shipgirls/Cheshire Party/painting/chaijun_3")
            .Text("Jan 2026/Read me.txt");

        ImportPlan plan = new ImportPlanner().Plan(tree.RootPath, TestContext.Current.CancellationToken);

        ExpectedMod[] expectedMods =
        [
            new ExpectedMod
            {
                Name = "Belfast Maid",
                Category = "skin",
                SubCategory = "static",
                Layout = ModLayout.ModFolder,
                Source = "Jan 2026/Shipgirls/Belfast Maid",
                Files = [("Jan 2026/Shipgirls/Belfast Maid/painting/beierfasite_2", "AssetBundles/painting/beierfasite_2")]
            },
            new ExpectedMod
            {
                Name = "Cheshire Party",
                Category = "skin",
                SubCategory = "static",
                Layout = ModLayout.ModFolder,
                Source = "Jan 2026/Shipgirls/Cheshire Party",
                Files = [("Jan 2026/Shipgirls/Cheshire Party/painting/chaijun_3", "AssetBundles/painting/chaijun_3")]
            }
        ];
        ExpectedIssue expectedIssue = new ExpectedIssue("Jan 2026/Read me.txt", ImportIssueKind.Ignored, ImportIssueReason.Note);
        ImportPlanAssert.Matches(tree, plan, expectedMods, [expectedIssue]);
    }

    [Fact]
    public void LooseBackgroundsByDateGiveAModPerBundleAndOnlyClashingNamesGetTheirFolderName()
    {
        using FolderTreeBuilder tree = new FolderTreeBuilder()
            .Bundle("Small Files/2026-09-19/bg_10")
            .Bundle("Small Files/2026-09-19/login")
            .Bundle("Small Files/2026-09-24/login")
            .Bundle("Small Files/2026-09-27/login_260924");

        ImportPlan plan = new ImportPlanner().Plan(tree.RootPath, TestContext.Current.CancellationToken);

        ExpectedMod[] expectedMods =
        [
            new ExpectedMod
            {
                Name = "bg_10",
                Category = "loading-screen",
                Layout = ModLayout.LooseBundle,
                Source = "Small Files/2026-09-19",
                Files = [("Small Files/2026-09-19/bg_10", "AssetBundles/loadingbg/bg_10")]
            },
            new ExpectedMod
            {
                Name = "login (2026-09-19)",
                Category = "login-screen",
                Layout = ModLayout.LooseBundle,
                Source = "Small Files/2026-09-19",
                Files = [("Small Files/2026-09-19/login", "AssetBundles/loadingbg/login")]
            },
            new ExpectedMod
            {
                Name = "login (2026-09-24)",
                Category = "login-screen",
                Layout = ModLayout.LooseBundle,
                Source = "Small Files/2026-09-24",
                Files = [("Small Files/2026-09-24/login", "AssetBundles/loadingbg/login")]
            },
            new ExpectedMod
            {
                Name = "login_260924",
                Category = "login-screen",
                Layout = ModLayout.LooseBundle,
                Source = "Small Files/2026-09-27",
                Files = [("Small Files/2026-09-27/login_260924", "AssetBundles/loadingbg/login_260924")]
            }
        ];
        ImportPlanAssert.Matches(tree, plan, expectedMods, []);
    }
}
