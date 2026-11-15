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
    public void AModHoldsTheFilesOfItsOwnCategoryAndACharacterPaintingASkins(string category, string fileCategory, bool expected)
    {
        bool holds = _classifier.CanHold(category, fileCategory);

        Assert.Equal(expected, holds);
    }
}
