using AzurLaneModManager.Mods.Classification;

namespace AzurLaneModManager.Mods.Tests.Classification;

public sealed class ModCategoryClassifierTests
{
    private readonly ModCategoryClassifier _classifier = new ModCategoryClassifier();

    [Theory]
    [InlineData("painting")]
    [InlineData("paintings")]
    [InlineData("paintingface")]
    [InlineData("live2d")]
    [InlineData("spinepainting")]
    [InlineData("char")]
    [InlineData("shipmodels")]
    [InlineData("shipyardicon")]
    [InlineData("herohrzicon")]
    [InlineData("squareicon")]
    [InlineData("qicon")]
    [InlineData("storyicon")]
    public void ABundleInASkinsDirectoryIsASkin(string gameDirectory)
    {
        string? category = _classifier.Classify(gameDirectory, "gaoxiong_4");

        Assert.Equal(ModConstants.Categories.Skin, category);
    }

    [Theory]
    [InlineData("login")]
    [InlineData("login_260924")]
    [InlineData("Login_0227")]
    public void ALoadingBackgroundNamedLoginIsALoginScreen(string fileName)
    {
        string? category = _classifier.Classify("loadingbg", fileName);

        Assert.Equal(ModConstants.Categories.LoginScreen, category);
    }

    [Theory]
    [InlineData("bg_10")]
    [InlineData("bg_build_1")]
    [InlineData("gaoxiong_4")]
    public void AnyOtherLoadingBackgroundIsALoadingScreen(string fileName)
    {
        string? category = _classifier.Classify("loadingbg", fileName);

        Assert.Equal(ModConstants.Categories.LoadingScreen, category);
    }

    // The gallery's copy of the loading screens, with their thumbnails: the game shows these with its custom loading screen setting on (2026-11-30).
    [Theory]
    [InlineData("bg_17")]
    [InlineData("bg_17_t")]
    [InlineData("BG_3")]
    public void AGalleryPictureNamedBgIsALoadingScreen(string fileName)
    {
        string? category = _classifier.Classify("gallerypic", fileName);

        Assert.Equal(ModConstants.Categories.LoadingScreen, category);
    }

    [Theory]
    [InlineData("loading_01")]
    [InlineData("loading_10")]
    [InlineData("Loading_04")]
    public void ABundleInTheFactionLoadingScreensDirectoryIsAFactionLoadingScreen(string fileName)
    {
        string? category = _classifier.Classify("newloading", fileName);

        Assert.Equal(ModConstants.Categories.FactionLoadingScreen, category);
    }

    [Theory]
    [InlineData("gallerypic12")]
    [InlineData("gallerypic12_t")]
    [InlineData("login")]
    public void AnyOtherGalleryPictureHasNoCategory(string fileName)
    {
        string? category = _classifier.Classify("gallerypic", fileName);

        Assert.Null(category);
    }

    [Fact]
    public void TheGameDirectorysLetterCaseDoesNotMatter()
    {
        string? category = _classifier.Classify("Painting", "gaoxiong_4");

        Assert.Equal(ModConstants.Categories.Skin, category);
    }

    [Theory]
    [InlineData("bg", "bg_10")]
    [InlineData("commonbg", "bg_10")]
    [InlineData("cue", "cv-30311")]
    public void ABundleInAnyOtherDirectoryHasNoCategory(string gameDirectory, string fileName)
    {
        string? category = _classifier.Classify(gameDirectory, fileName);

        Assert.Null(category);
    }

    // A character painting is a painting of a character that is not a ship: its files go where a skin's go.
    [Theory]
    [InlineData(ModConstants.Categories.Skin, ModConstants.Categories.Skin, true)]
    [InlineData(ModConstants.Categories.CharacterPainting, ModConstants.Categories.Skin, true)]
    [InlineData(ModConstants.Categories.LoadingScreen, ModConstants.Categories.LoadingScreen, true)]
    [InlineData(ModConstants.Categories.Skin, ModConstants.Categories.LoadingScreen, false)]
    [InlineData(ModConstants.Categories.CharacterPainting, ModConstants.Categories.LoginScreen, false)]
    [InlineData(ModConstants.Categories.LoadingScreen, ModConstants.Categories.LoginScreen, false)]
    [InlineData(ModConstants.Categories.FactionLoadingScreen, ModConstants.Categories.FactionLoadingScreen, true)]
    [InlineData(ModConstants.Categories.LoadingScreen, ModConstants.Categories.FactionLoadingScreen, false)]
    [InlineData(ModConstants.Categories.FactionLoadingScreen, ModConstants.Categories.LoadingScreen, false)]
    public void AModHoldsTheFilesOfItsOwnCategoryAndACharacterPaintingASkins(string category, string fileCategory, bool expected)
    {
        bool holds = _classifier.CanHold(category, fileCategory);

        Assert.Equal(expected, holds);
    }
}
