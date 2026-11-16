using AzurLaneModManager.Importing.Models.Planning;
using AzurLaneModManager.Importing.Planning;
using AzurLaneModManager.Importing.Tests.Support;
using AzurLaneModManager.Tests.Support.ShipsAndCharacters;

namespace AzurLaneModManager.Importing.Tests.Layouts;

/// <summary>
/// Scenarios 1 to 4 of the importer design: a single mod.
/// </summary>
public sealed class SingleModTests
{
    private const string AmagiDirectory = "Amagi(CV) - Throne of Fallen Petals Mod [live2d]";

    private static readonly ExpectedMod AmagiMod = new ExpectedMod
    {
        Name = "Amagi(CV) - Throne of Fallen Petals Mod",
        Category = "skin",
        SubCategory = "live2d",
        ShipOrCharacterIds = [TestShips.AmagiCv],
        Layout = ModLayout.ModDirectory,
        Source = AmagiDirectory,
        Files = [($"{AmagiDirectory}/live2d/tiancheng_cv_2", "AssetBundles/live2d/tiancheng_cv_2")]
    };

    [Fact]
    public void AModDirectoryWithOneGameDirectoryGivesOneMod()
    {
        using DirectoryTreeBuilder tree = new DirectoryTreeBuilder()
            .Bundle($"{AmagiDirectory}/live2d/tiancheng_cv_2");

        ImportPlan plan = new ImportPlanner().Plan(tree.RootPath, TestShipsAndCharacters.Index, null, TestContext.Current.CancellationToken);

        ImportPlanAssert.Matches(tree, plan, [AmagiMod], []);
    }

    [Fact]
    public void PointedAtTheModDirectoryItselfGivesTheSameMod()
    {
        using DirectoryTreeBuilder tree = new DirectoryTreeBuilder()
            .Bundle($"{AmagiDirectory}/live2d/tiancheng_cv_2");

        ImportPlan plan = new ImportPlanner().Plan(tree.GetFullPath(AmagiDirectory), TestShipsAndCharacters.Index, null, TestContext.Current.CancellationToken);

        ImportPlanAssert.Matches(tree, plan, [AmagiMod], []);
    }

    [Fact]
    public void AModWithSeveralGameDirectoriesGivesOneModWithTheLargestImageAsThePreview()
    {
        using DirectoryTreeBuilder tree = new DirectoryTreeBuilder()
            .Bundle("Littorio Office Lady/painting/lituoliao_5")
            .Bundle("Littorio Office Lady/painting/lituoliao_5_n")
            .Bundle("Littorio Office Lady/painting/lituoliao_5_rw")
            .Bundle("Littorio Office Lady/painting/lituoliao_5_tex")
            .Bundle("Littorio Office Lady/paintingface/lituoliao_5")
            .Bundle("Littorio Office Lady/shipyardicon/lituoliao_5")
            .Image("Littorio Office Lady/lituoliao_5_rw-pic.png", 500)
            .Image("Littorio Office Lady/00426-6355932.png", 100);

        ImportPlan plan = new ImportPlanner().Plan(tree.RootPath, TestShipsAndCharacters.Index, null, TestContext.Current.CancellationToken);

        ExpectedMod expectedMod = new ExpectedMod
        {
            Name = "Littorio Office Lady",
            Category = "skin",
            SubCategory = "static",
            ShipOrCharacterIds = [TestShips.Littorio],
            Layout = ModLayout.ModDirectory,
            Source = "Littorio Office Lady",
            Preview = "Littorio Office Lady/lituoliao_5_rw-pic.png",
            Files =
            [
                ("Littorio Office Lady/painting/lituoliao_5", "AssetBundles/painting/lituoliao_5"),
                ("Littorio Office Lady/painting/lituoliao_5_n", "AssetBundles/painting/lituoliao_5_n"),
                ("Littorio Office Lady/painting/lituoliao_5_rw", "AssetBundles/painting/lituoliao_5_rw"),
                ("Littorio Office Lady/painting/lituoliao_5_tex", "AssetBundles/painting/lituoliao_5_tex"),
                ("Littorio Office Lady/paintingface/lituoliao_5", "AssetBundles/paintingface/lituoliao_5"),
                ("Littorio Office Lady/shipyardicon/lituoliao_5", "AssetBundles/shipyardicon/lituoliao_5")
            ]
        };
        ExpectedIssue expectedIssue = new ExpectedIssue("Littorio Office Lady/00426-6355932.png", ImportIssueKind.Ignored, ImportIssueReason.NonPrimaryPreview);
        ImportPlanAssert.Matches(tree, plan, [expectedMod], [expectedIssue]);
    }

    [Fact]
    public void TheFullSizeImageIsThePreviewAndNotTheSmallOneNamedLikeAPreview()
    {
        using DirectoryTreeBuilder tree = new DirectoryTreeBuilder()
            .Bundle("Belfast Maid/painting/beierfasite_2")
            .Image("Belfast Maid/artwork.png", 900)
            .Image("Belfast Maid/p.png", 200);

        ImportPlan plan = new ImportPlanner().Plan(tree.RootPath, TestShipsAndCharacters.Index, null, TestContext.Current.CancellationToken);

        ExpectedMod expectedMod = new ExpectedMod
        {
            Name = "Belfast Maid",
            Category = "skin",
            SubCategory = "static",
            ShipOrCharacterIds = [TestShips.Belfast],
            Layout = ModLayout.ModDirectory,
            Source = "Belfast Maid",
            Preview = "Belfast Maid/artwork.png",
            Files = [("Belfast Maid/painting/beierfasite_2", "AssetBundles/painting/beierfasite_2")]
        };
        ExpectedIssue expectedIssue = new ExpectedIssue("Belfast Maid/p.png", ImportIssueKind.Ignored, ImportIssueReason.NonPrimaryPreview);
        ImportPlanAssert.Matches(tree, plan, [expectedMod], [expectedIssue]);
    }

    [Fact]
    public void AModWithASpinepaintingDirectoryAndNoTagIsADynamicSkin()
    {
        using DirectoryTreeBuilder tree = new DirectoryTreeBuilder()
            .Bundle("Taihou Wedding/painting/dafeng_4")
            .Bundle("Taihou Wedding/spinepainting/dafeng_4");

        ImportPlan plan = new ImportPlanner().Plan(tree.RootPath, TestShipsAndCharacters.Index, null, TestContext.Current.CancellationToken);

        ExpectedMod expectedMod = new ExpectedMod
        {
            Name = "Taihou Wedding",
            Category = "skin",
            SubCategory = "dynamic",
            ShipOrCharacterIds = [TestShips.Taihou],
            Layout = ModLayout.ModDirectory,
            Source = "Taihou Wedding",
            Files =
            [
                ("Taihou Wedding/painting/dafeng_4", "AssetBundles/painting/dafeng_4"),
                ("Taihou Wedding/spinepainting/dafeng_4", "AssetBundles/spinepainting/dafeng_4")
            ]
        };
        ImportPlanAssert.Matches(tree, plan, [expectedMod], []);
    }

    [Fact]
    public void AModWithLive2DAndSpinepaintingBundlesIsALive2DSkin()
    {
        using DirectoryTreeBuilder tree = new DirectoryTreeBuilder()
            .Bundle("Taihou Wedding/live2d/dafeng_4")
            .Bundle("Taihou Wedding/spinepainting/dafeng_4");

        ImportPlan plan = new ImportPlanner().Plan(tree.RootPath, TestShipsAndCharacters.Index, null, TestContext.Current.CancellationToken);

        ExpectedMod expectedMod = new ExpectedMod
        {
            Name = "Taihou Wedding",
            Category = "skin",
            SubCategory = "live2d",
            ShipOrCharacterIds = [TestShips.Taihou],
            Layout = ModLayout.ModDirectory,
            Source = "Taihou Wedding",
            Files =
            [
                ("Taihou Wedding/live2d/dafeng_4", "AssetBundles/live2d/dafeng_4"),
                ("Taihou Wedding/spinepainting/dafeng_4", "AssetBundles/spinepainting/dafeng_4")
            ]
        };
        ImportPlanAssert.Matches(tree, plan, [expectedMod], []);
    }

    [Fact]
    public void TagsInTheDirectoryNameAreLeftOutOfTheNameAndNotUsed()
    {
        using DirectoryTreeBuilder tree = new DirectoryTreeBuilder()
            .Bundle("Belfast Maid [live2d] [dynamic]/painting/beierfasite_2");

        ImportPlan plan = new ImportPlanner().Plan(tree.RootPath, TestShipsAndCharacters.Index, null, TestContext.Current.CancellationToken);

        ExpectedMod expectedMod = new ExpectedMod
        {
            Name = "Belfast Maid",
            Category = "skin",
            SubCategory = "static",
            ShipOrCharacterIds = [TestShips.Belfast],
            Layout = ModLayout.ModDirectory,
            Source = "Belfast Maid [live2d] [dynamic]",
            Files = [("Belfast Maid [live2d] [dynamic]/painting/beierfasite_2", "AssetBundles/painting/beierfasite_2")]
        };
        ImportPlanAssert.Matches(tree, plan, [expectedMod], []);
    }

    // A loose bundle goes where its bundle says it belongs (user, 2026-10-22), which gives its category as for any mod; its name alone never decided it (user, 2026-10-04).
    [Theory]
    [InlineData("bg_10", "loadingbg/bg_10", "loading-screen", null, null)]
    [InlineData("login", "loadingbg/login", "login-screen", null, null)]
    [InlineData("beianpudunii_2", "painting/beianpudunii_2", "skin", "static", TestShips.NorthamptonII)]
    public void ALooseBundleGoesToTheGamePathItsBundleNamesAndGetsItsKindFromThat(string bundleName, string gamePath, string category, string? subCategory, int? shipId)
    {
        using DirectoryTreeBuilder tree = new DirectoryTreeBuilder()
            .Bundle(bundleName, gamePath);

        ImportPlan plan = new ImportPlanner().Plan(tree.GetFullPath(bundleName), TestShipsAndCharacters.Index, null, TestContext.Current.CancellationToken);

        ExpectedMod expectedMod = new ExpectedMod
        {
            Name = bundleName,
            Category = category,
            SubCategory = subCategory,
            ShipOrCharacterIds = shipId is null ? [] : [shipId.Value],
            Layout = ModLayout.LooseBundle,
            Source = ".",
            Files = [(bundleName, $"AssetBundles/{gamePath}")]
        };
        ImportPlanAssert.Matches(tree, plan, [expectedMod], []);
    }
}
