using AzurLaneModManager.Importing.Planning;
using AzurLaneModManager.Tests.Support;

namespace AzurLaneModManager.Tests.Importing;

/// <summary>
/// Scenarios 1 to 4 of the importer design: a single mod.
/// </summary>
public sealed class SingleModTests
{
    private const string AmagiFolder = "Amagi(CV) - Throne of Fallen Petals Mod [live2d]";

    private static readonly ExpectedMod AmagiMod = new ExpectedMod
    {
        Name = "Amagi(CV) - Throne of Fallen Petals Mod",
        Category = "skin",
        SubCategory = "live2d",
        Tags = ["live2d"],
        Ship = "Amagi(CV)",
        Layout = ModLayout.ModFolder,
        Source = AmagiFolder,
        Files = [($"{AmagiFolder}/live2d/tiancheng_cv_2", "AssetBundles/live2d/tiancheng_cv_2")]
    };

    [Fact]
    public void AModFolderWithOneGameFolderGivesOneMod()
    {
        using FolderTreeBuilder tree = new FolderTreeBuilder()
            .Bundle($"{AmagiFolder}/live2d/tiancheng_cv_2");

        ImportPlan plan = new ImportPlanner().Plan(tree.RootPath, TestContext.Current.CancellationToken);

        ImportPlanAssert.Matches(tree, plan, [AmagiMod], []);
    }

    [Fact]
    public void PointedAtTheModFolderItselfGivesTheSameMod()
    {
        using FolderTreeBuilder tree = new FolderTreeBuilder()
            .Bundle($"{AmagiFolder}/live2d/tiancheng_cv_2");

        ImportPlan plan = new ImportPlanner().Plan(tree.GetFullPath(AmagiFolder), TestContext.Current.CancellationToken);

        ImportPlanAssert.Matches(tree, plan, [AmagiMod], []);
    }

    [Fact]
    public void AModWithSeveralGameFoldersGivesOneModWithThePreviewNamedLikeOne()
    {
        using FolderTreeBuilder tree = new FolderTreeBuilder()
            .Bundle("Littorio Office Lady/painting/lituoliao_5")
            .Bundle("Littorio Office Lady/painting/lituoliao_5_n")
            .Bundle("Littorio Office Lady/painting/lituoliao_5_rw")
            .Bundle("Littorio Office Lady/painting/lituoliao_5_tex")
            .Bundle("Littorio Office Lady/paintingface/lituoliao_5")
            .Bundle("Littorio Office Lady/shipyardicon/lituoliao_5")
            .Image("Littorio Office Lady/lituoliao_5_rw-pic.png", 500)
            .Image("Littorio Office Lady/00426-6355932.png", 100);

        ImportPlan plan = new ImportPlanner().Plan(tree.RootPath, TestContext.Current.CancellationToken);

        ExpectedMod expectedMod = new ExpectedMod
        {
            Name = "Littorio Office Lady",
            Category = "skin",
            SubCategory = "static",
            Layout = ModLayout.ModFolder,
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
    public void WithoutAnImageNamedLikeAPreviewTheSmallestImageIsThePreview()
    {
        using FolderTreeBuilder tree = new FolderTreeBuilder()
            .Bundle("Belfast Maid/painting/beierfasite_2")
            .Image("Belfast Maid/artwork.png", 900)
            .Image("Belfast Maid/small.jpg", 200);

        ImportPlan plan = new ImportPlanner().Plan(tree.RootPath, TestContext.Current.CancellationToken);

        ExpectedMod expectedMod = new ExpectedMod
        {
            Name = "Belfast Maid",
            Category = "skin",
            SubCategory = "static",
            Layout = ModLayout.ModFolder,
            Source = "Belfast Maid",
            Preview = "Belfast Maid/small.jpg",
            Files = [("Belfast Maid/painting/beierfasite_2", "AssetBundles/painting/beierfasite_2")]
        };
        ExpectedIssue expectedIssue = new ExpectedIssue("Belfast Maid/artwork.png", ImportIssueKind.Ignored, ImportIssueReason.NonPrimaryPreview);
        ImportPlanAssert.Matches(tree, plan, [expectedMod], [expectedIssue]);
    }

    [Fact]
    public void AModWithASpinepaintingFolderAndNoTagIsADynamicSkin()
    {
        using FolderTreeBuilder tree = new FolderTreeBuilder()
            .Bundle("Taihou Wedding/painting/dafeng_4")
            .Bundle("Taihou Wedding/spinepainting/dafeng_4");

        ImportPlan plan = new ImportPlanner().Plan(tree.RootPath, TestContext.Current.CancellationToken);

        ExpectedMod expectedMod = new ExpectedMod
        {
            Name = "Taihou Wedding",
            Category = "skin",
            SubCategory = "dynamic",
            Layout = ModLayout.ModFolder,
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
    public void ALooseBackgroundBundleIsALoadingScreen()
    {
        using FolderTreeBuilder tree = new FolderTreeBuilder()
            .Bundle("bg_10");

        ImportPlan plan = new ImportPlanner().Plan(tree.GetFullPath("bg_10"), TestContext.Current.CancellationToken);

        ExpectedMod expectedMod = new ExpectedMod
        {
            Name = "bg_10",
            Category = "loading-screen",
            Layout = ModLayout.LooseBundle,
            Source = ".",
            Files = [("bg_10", "AssetBundles/loadingbg/bg_10")]
        };
        ImportPlanAssert.Matches(tree, plan, [expectedMod], []);
    }

    [Fact]
    public void ALooseLoginBundleIsALoginScreen()
    {
        using FolderTreeBuilder tree = new FolderTreeBuilder()
            .Bundle("login");

        ImportPlan plan = new ImportPlanner().Plan(tree.GetFullPath("login"), TestContext.Current.CancellationToken);

        ExpectedMod expectedMod = new ExpectedMod
        {
            Name = "login",
            Category = "login-screen",
            Layout = ModLayout.LooseBundle,
            Source = ".",
            Files = [("login", "AssetBundles/loadingbg/login")]
        };
        ImportPlanAssert.Matches(tree, plan, [expectedMod], []);
    }

    [Fact]
    public void ALooseBundleWithAnUnknownNameHasNoGameFolderOrCategoryAndNeedsAManualReview()
    {
        using FolderTreeBuilder tree = new FolderTreeBuilder()
            .Bundle("beianpudunii_2");

        ImportPlan plan = new ImportPlanner().Plan(tree.GetFullPath("beianpudunii_2"), TestContext.Current.CancellationToken);

        ExpectedMod expectedMod = new ExpectedMod
        {
            Name = "beianpudunii_2",
            Category = "",
            Layout = ModLayout.LooseBundle,
            Source = ".",
            ManualReviewReasons = [ManualReviewReason.GameFolderUnknown],
            Files = [("beianpudunii_2", null)]
        };
        ImportPlanAssert.Matches(tree, plan, [expectedMod], []);
    }
}
