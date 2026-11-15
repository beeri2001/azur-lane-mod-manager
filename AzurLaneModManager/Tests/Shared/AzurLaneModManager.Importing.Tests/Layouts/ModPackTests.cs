using AzurLaneModManager.Importing.Models.Planning;
using AzurLaneModManager.Importing.Planning;
using AzurLaneModManager.Importing.Tests.Support;
using AzurLaneModManager.Tests.Support.ShipsAndCharacters;

namespace AzurLaneModManager.Importing.Tests.Layouts;

/// <summary>
/// Scenarios 5 to 7 of the importer design: mod-packs in one layout.
/// </summary>
public sealed class ModPackTests
{
    [Fact]
    public void AModPackOfModDirectoriesGivesAModPerDirectoryAndAnIssueForAnEmptyDirectory()
    {
        using DirectoryTreeBuilder tree = new DirectoryTreeBuilder()
            .Bundle("Amagi Mod [live2d]/live2d/tiancheng_cv_2")
            .Bundle("Belfast Maid/painting/beierfasite_2")
            .Bundle("Cheshire Party/painting/chaijun_3")
            .EmptyDirectory("Empty");

        ImportPlan plan = new ImportPlanner().Plan(tree.RootPath, TestShipsAndCharacters.Index, null, TestContext.Current.CancellationToken);

        ExpectedMod[] expectedMods =
        [
            new ExpectedMod
            {
                Name = "Amagi Mod",
                Category = "skin",
                SubCategory = "live2d",
                ShipOrCharacterIds = [TestShips.AmagiCv],
                Layout = ModLayout.ModDirectory,
                Source = "Amagi Mod [live2d]",
                Files = [("Amagi Mod [live2d]/live2d/tiancheng_cv_2", "AssetBundles/live2d/tiancheng_cv_2")]
            },
            new ExpectedMod
            {
                Name = "Belfast Maid",
                Category = "skin",
                SubCategory = "static",
                ShipOrCharacterIds = [TestShips.Belfast],
                Layout = ModLayout.ModDirectory,
                Source = "Belfast Maid",
                Files = [("Belfast Maid/painting/beierfasite_2", "AssetBundles/painting/beierfasite_2")]
            },
            new ExpectedMod
            {
                Name = "Cheshire Party",
                Category = "skin",
                SubCategory = "static",
                ShipOrCharacterIds = [TestShips.Cheshire],
                Layout = ModLayout.ModDirectory,
                Source = "Cheshire Party",
                Files = [("Cheshire Party/painting/chaijun_3", "AssetBundles/painting/chaijun_3")]
            }
        ];
        ExpectedIssue expectedIssue = new ExpectedIssue("Empty", ImportIssueKind.Ignored, ImportIssueReason.EmptyDirectory);
        ImportPlanAssert.Matches(tree, plan, expectedMods, [expectedIssue]);
    }

    [Fact]
    public void AModPackInsideAModPackGivesItsModsAndIgnoresTheReadme()
    {
        using DirectoryTreeBuilder tree = new DirectoryTreeBuilder()
            .Bundle("Jan 2026/Shipgirls/Belfast Maid/painting/beierfasite_2")
            .Bundle("Jan 2026/Shipgirls/Cheshire Party/painting/chaijun_3")
            .Text("Jan 2026/Read me.txt");

        ImportPlan plan = new ImportPlanner().Plan(tree.RootPath, TestShipsAndCharacters.Index, null, TestContext.Current.CancellationToken);

        ExpectedMod[] expectedMods =
        [
            new ExpectedMod
            {
                Name = "Belfast Maid",
                Category = "skin",
                SubCategory = "static",
                ShipOrCharacterIds = [TestShips.Belfast],
                Layout = ModLayout.ModDirectory,
                Source = "Jan 2026/Shipgirls/Belfast Maid",
                Files = [("Jan 2026/Shipgirls/Belfast Maid/painting/beierfasite_2", "AssetBundles/painting/beierfasite_2")]
            },
            new ExpectedMod
            {
                Name = "Cheshire Party",
                Category = "skin",
                SubCategory = "static",
                ShipOrCharacterIds = [TestShips.Cheshire],
                Layout = ModLayout.ModDirectory,
                Source = "Jan 2026/Shipgirls/Cheshire Party",
                Files = [("Jan 2026/Shipgirls/Cheshire Party/painting/chaijun_3", "AssetBundles/painting/chaijun_3")]
            }
        ];
        ExpectedIssue expectedIssue = new ExpectedIssue("Jan 2026/Read me.txt", ImportIssueKind.Ignored, ImportIssueReason.Note);
        ImportPlanAssert.Matches(tree, plan, expectedMods, [expectedIssue]);
    }

    [Fact]
    public void LooseBundlesByDateGiveAModPerBundleAndOnlyClashingNamesGetTheirDirectoryName()
    {
        using DirectoryTreeBuilder tree = new DirectoryTreeBuilder()
            .Bundle("Small Files/2026-09-19/bg_10", "loadingbg/bg_10")
            .Bundle("Small Files/2026-09-19/login", "loadingbg/login")
            .Bundle("Small Files/2026-09-24/login", "loadingbg/login")
            .Bundle("Small Files/2026-09-27/login_260924", "loadingbg/login_260924");

        ImportPlan plan = new ImportPlanner().Plan(tree.RootPath, TestShipsAndCharacters.Index, null, TestContext.Current.CancellationToken);

        ExpectedMod[] expectedMods =
        [
            BuildLooseBundle("bg_10", "loading-screen", "Small Files/2026-09-19", "bg_10"),
            BuildLooseBundle("login (2026-09-19)", "login-screen", "Small Files/2026-09-19", "login"),
            BuildLooseBundle("login (2026-09-24)", "login-screen", "Small Files/2026-09-24", "login"),
            BuildLooseBundle("login_260924", "login-screen", "Small Files/2026-09-27", "login_260924")
        ];
        ImportPlanAssert.Matches(tree, plan, expectedMods, []);
    }

    // A loose bundle goes where its bundle says, here the loading backgrounds, which makes its category.
    private static ExpectedMod BuildLooseBundle(string name, string category, string source, string bundleName) =>
        new ExpectedMod
        {
            Name = name,
            Category = category,
            Layout = ModLayout.LooseBundle,
            Source = source,
            Files = [($"{source}/{bundleName}", $"AssetBundles/loadingbg/{bundleName}")]
        };
}
