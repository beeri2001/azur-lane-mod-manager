using AzurLaneModManager.Importing.Models.Planning;
using AzurLaneModManager.Importing.Models.Reviewing;
using AzurLaneModManager.Importing.Planning;
using AzurLaneModManager.Importing.Reviewing;
using AzurLaneModManager.Importing.Tests.Support;
using AzurLaneModManager.Mods.Validation;
using AzurLaneModManager.Tests.Support.Importing;

namespace AzurLaneModManager.Importing.Tests.Bundles;

/// <summary>
/// A mod directory with a stray file of another skin (user, 2026-11-05): when some of its skins have no character texture, only painting files that do not work on their
///  own (user, 2026-12-01), it stays one mod, which is invalid: the stray files have to go from its directory, outside the app.
/// </summary>
public sealed class OtherSkinFileTests
{
    private readonly ImportReviewValidator _validator = new ImportReviewValidator(new ModMetadataValidator());

    [Fact]
    public void ASkinWithoutACharacterTextureNextToOneWithItStaysInTheModAsAStrayFile()
    {
        using DirectoryTreeBuilder tree = new DirectoryTreeBuilder()
            .Bundle("Takao Default/painting/gaoxiong_tex")
            .Bundle("Takao Default/shipyardicon/gaoxiong")
            .Bundle("Takao Default/painting/gaoxiong_4");

        ProposedMod mod = Assert.Single(Plan(tree).Mods);

        Assert.Equal("Takao Default", mod.ModDraft.Name);
        Assert.Equal(ModLayout.ModDirectory, mod.Layout);
        Assert.Equal(3, mod.Files.Count);
        ProposedFile strayFile = Assert.Single(mod.Files, file => file.IsOfOtherSkin);
        Assert.Equal("AssetBundles/painting/gaoxiong_4", strayFile.TargetPath);
    }

    [Fact]
    public void ASkinWithoutACharacterTextureNextToSeveralWithOneStaysInTheModAsAStrayFile()
    {
        using DirectoryTreeBuilder tree = new DirectoryTreeBuilder()
            .Bundle("Takao Default/painting/gaoxiong_tex")
            .Bundle("Takao Default/painting/gaoxiong_4_tex")
            .Bundle("Takao Default/painting/aidang");

        ProposedMod mod = Assert.Single(Plan(tree).Mods);

        Assert.Equal("Takao Default", mod.ModDraft.Name);
        Assert.Equal(ModLayout.ModDirectory, mod.Layout);
        Assert.Equal(3, mod.Files.Count);
        ProposedFile strayFile = Assert.Single(mod.Files, file => file.IsOfOtherSkin);
        Assert.Equal("AssetBundles/painting/aidang", strayFile.TargetPath);
    }

    [Fact]
    public void ASkinWithOnlyABackgroundTextureNextToOneWithACharacterTextureStaysInTheModAsAStrayFile()
    {
        using DirectoryTreeBuilder tree = new DirectoryTreeBuilder()
            .Bundle("Takao Default/painting/gaoxiong_tex")
            .Bundle("Takao Default/painting/gaoxiong_4_bj_tex");

        ProposedMod mod = Assert.Single(Plan(tree).Mods);

        Assert.Equal("Takao Default", mod.ModDraft.Name);
        ProposedFile strayFile = Assert.Single(mod.Files, file => file.IsOfOtherSkin);
        Assert.Equal("AssetBundles/painting/gaoxiong_4_bj_tex", strayFile.TargetPath);
    }

    [Fact]
    public void AModWithAStrayFileNextToSeveralSkinsIsInvalid()
    {
        using DirectoryTreeBuilder tree = new DirectoryTreeBuilder()
            .Bundle("Takao Default/painting/gaoxiong_tex")
            .Bundle("Takao Default/painting/gaoxiong_4_tex")
            .Bundle("Takao Default/painting/aidang");
        ReviewedMod mod = new ReviewedMod(Assert.Single(Plan(tree).Mods));

        Assert.Equal([ModReviewProblem.FilesOfOtherSkin], FindProblems(mod));
        Assert.Equal(ModReviewState.Invalid, GetState(mod));
    }

    // A painting face, a dock card or another bundle outside the painting directory works in the game on its own, so its skin is a mod of its own, not a stray
    //  (user, 2026-12-01: modded game files hold many of these).
    [Theory]
    [InlineData("paintingface")]
    [InlineData("shipyardicon")]
    [InlineData("squareicon")]
    public void ASkinWithOnlyABundleThatWorksOnItsOwnNextToOneWithATextureIsSplit(string gameDirectory)
    {
        using DirectoryTreeBuilder tree = new DirectoryTreeBuilder()
            .Bundle("Takao Default/painting/gaoxiong_tex")
            .Bundle($"Takao Default/{gameDirectory}/gaoxiong_4");

        ImportPlan plan = Plan(tree);

        Assert.Equal(2, plan.Mods.Count);
        Assert.DoesNotContain(plan.Mods.SelectMany(mod => mod.Files), file => file.IsOfOtherSkin);
    }

    [Fact]
    public void TwoSkinsWithAPaintingTextureEachAreSplit()
    {
        using DirectoryTreeBuilder tree = new DirectoryTreeBuilder()
            .Bundle("Takao Two/painting/gaoxiong_tex")
            .Bundle("Takao Two/painting/gaoxiong_4_tex");

        ImportPlan plan = Plan(tree);

        Assert.Equal(2, plan.Mods.Count);
        Assert.DoesNotContain(plan.Mods.SelectMany(mod => mod.Files), file => file.IsOfOtherSkin);
    }

    [Theory]
    [InlineData("live2d")]
    [InlineData("spinepainting")]
    [InlineData("paintings")]
    public void ASkinWithOnlyABundleOfACharacterTextureDirectoryIsSplit(string gameDirectory)
    {
        using DirectoryTreeBuilder tree = new DirectoryTreeBuilder()
            .Bundle("Takao Two/painting/gaoxiong_tex")
            .Bundle($"Takao Two/{gameDirectory}/gaoxiong_4");

        ImportPlan plan = Plan(tree);

        Assert.Equal(2, plan.Mods.Count);
        Assert.DoesNotContain(plan.Mods.SelectMany(mod => mod.Files), file => file.IsOfOtherSkin);
    }

    [Fact]
    public void SkinsWithoutAnyCharacterTextureAreSplit()
    {
        using DirectoryTreeBuilder tree = new DirectoryTreeBuilder()
            .Bundle("Takao Two/painting/gaoxiong")
            .Bundle("Takao Two/painting/gaoxiong_4");

        ImportPlan plan = Plan(tree);

        Assert.Equal(2, plan.Mods.Count);
        Assert.DoesNotContain(plan.Mods.SelectMany(mod => mod.Files), file => file.IsOfOtherSkin);
    }

    [Fact]
    public void ADumpWithABundleThatIsNoSkinIsSplit()
    {
        using DirectoryTreeBuilder tree = new DirectoryTreeBuilder()
            .Bundle("Dump/painting/gaoxiong_tex")
            .Bundle("Dump/painting/gaoxiong_4")
            .Bundle("Dump/loadingbg/bg_10");

        ImportPlan plan = Plan(tree);

        Assert.Equal(3, plan.Mods.Count);
        Assert.DoesNotContain(plan.Mods.SelectMany(mod => mod.Files), file => file.IsOfOtherSkin);
    }

    [Fact]
    public void AModWithStrayFilesIsInvalid()
    {
        using DirectoryTreeBuilder tree = StrayFileTree();
        ReviewedMod mod = new ReviewedMod(Assert.Single(Plan(tree).Mods));

        Assert.Equal([ModReviewProblem.FilesOfOtherSkin], FindProblems(mod));
        Assert.Equal(ModReviewState.Invalid, GetState(mod));
    }

    [Fact]
    public void AModWithStrayFilesThatIsLeftOutHasNoProblems()
    {
        using DirectoryTreeBuilder tree = StrayFileTree();
        ReviewedMod mod = new ReviewedMod(Assert.Single(Plan(tree).Mods)) { IsIncluded = false };

        Assert.Empty(FindProblems(mod));
        Assert.Equal(ModReviewState.Excluded, GetState(mod));
    }

    private static DirectoryTreeBuilder StrayFileTree() =>
        new DirectoryTreeBuilder()
            .Bundle("Takao Default/painting/gaoxiong_tex")
            .Bundle("Takao Default/painting/gaoxiong_4");

    private static ImportPlan Plan(DirectoryTreeBuilder tree) =>
        TestImportPlanner.Create().Plan(tree.RootPath, null, TestContext.Current.CancellationToken);

    private IReadOnlyList<ModReviewProblem> FindProblems(ReviewedMod mod) =>
        _validator.Validate([mod], []).Single();

    private ModReviewState GetState(ReviewedMod mod) =>
        _validator.GetState(mod, FindProblems(mod));
}
