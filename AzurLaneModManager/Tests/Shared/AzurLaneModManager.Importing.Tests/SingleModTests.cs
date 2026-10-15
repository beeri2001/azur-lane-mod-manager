using AzurLaneModManager.Importing.Models.Planning;
using AzurLaneModManager.Importing.Planning;
using AzurLaneModManager.Importing.Tests.Support;

namespace AzurLaneModManager.Importing.Tests;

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
        Tags = ["live2d"],
        Ship = "Amagi(CV)",
        Layout = ModLayout.ModDirectory,
        Source = AmagiDirectory,
        Files = [($"{AmagiDirectory}/live2d/tiancheng_cv_2", "AssetBundles/live2d/tiancheng_cv_2")]
    };

    [Fact]
    public void AModDirectoryWithOneGameDirectoryGivesOneMod()
    {
        using DirectoryTreeBuilder tree = new DirectoryTreeBuilder()
            .Bundle($"{AmagiDirectory}/live2d/tiancheng_cv_2");

        ImportPlan plan = new ImportPlanner().Plan(tree.RootPath, TestContext.Current.CancellationToken);

        ImportPlanAssert.Matches(tree, plan, [AmagiMod], []);
    }

    [Fact]
    public void PointedAtTheModDirectoryItselfGivesTheSameMod()
    {
        using DirectoryTreeBuilder tree = new DirectoryTreeBuilder()
            .Bundle($"{AmagiDirectory}/live2d/tiancheng_cv_2");

        ImportPlan plan = new ImportPlanner().Plan(tree.GetFullPath(AmagiDirectory), TestContext.Current.CancellationToken);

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

        ImportPlan plan = new ImportPlanner().Plan(tree.RootPath, TestContext.Current.CancellationToken);

        ExpectedMod expectedMod = new ExpectedMod
        {
            Name = "Littorio Office Lady",
            Category = "skin",
            SubCategory = "static",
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

        ImportPlan plan = new ImportPlanner().Plan(tree.RootPath, TestContext.Current.CancellationToken);

        ExpectedMod expectedMod = new ExpectedMod
        {
            Name = "Belfast Maid",
            Category = "skin",
            SubCategory = "static",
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

        ImportPlan plan = new ImportPlanner().Plan(tree.RootPath, TestContext.Current.CancellationToken);

        ExpectedMod expectedMod = new ExpectedMod
        {
            Name = "Taihou Wedding",
            Category = "skin",
            SubCategory = "dynamic",
            Tags = ["dynamic"],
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
    public void AModWithLive2DAndSpinepaintingBundlesGetsBothTags()
    {
        using DirectoryTreeBuilder tree = new DirectoryTreeBuilder()
            .Bundle("Taihou Wedding/live2d/dafeng_4")
            .Bundle("Taihou Wedding/spinepainting/dafeng_4");

        ImportPlan plan = new ImportPlanner().Plan(tree.RootPath, TestContext.Current.CancellationToken);

        ExpectedMod expectedMod = new ExpectedMod
        {
            Name = "Taihou Wedding",
            Category = "skin",
            SubCategory = "live2d",
            Tags = ["live2d", "dynamic"],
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

        ImportPlan plan = new ImportPlanner().Plan(tree.RootPath, TestContext.Current.CancellationToken);

        ExpectedMod expectedMod = new ExpectedMod
        {
            Name = "Belfast Maid",
            Category = "skin",
            SubCategory = "static",
            Layout = ModLayout.ModDirectory,
            Source = "Belfast Maid [live2d] [dynamic]",
            Files = [("Belfast Maid [live2d] [dynamic]/painting/beierfasite_2", "AssetBundles/painting/beierfasite_2")]
        };
        ImportPlanAssert.Matches(tree, plan, [expectedMod], []);
    }

    // A loose bundle's name does not decide its game directory, not even a name like a background's (user, 2026-10-04):
    // the user picks it when reviewing the plan.
    [Theory]
    [InlineData("bg_10")]
    [InlineData("login")]
    [InlineData("beianpudunii_2")]
    public void ALooseBundleHasNoGameDirectoryOrCategoryAndNeedsAManualReview(string bundleName)
    {
        using DirectoryTreeBuilder tree = new DirectoryTreeBuilder()
            .Bundle(bundleName);

        ImportPlan plan = new ImportPlanner().Plan(tree.GetFullPath(bundleName), TestContext.Current.CancellationToken);

        ExpectedMod expectedMod = new ExpectedMod
        {
            Name = bundleName,
            Category = "",
            Layout = ModLayout.LooseBundle,
            Source = ".",
            ManualReviewReasons = [ManualReviewReason.GameDirectoryUnknown],
            Files = [(bundleName, null)]
        };
        ImportPlanAssert.Matches(tree, plan, [expectedMod], []);
    }
}
