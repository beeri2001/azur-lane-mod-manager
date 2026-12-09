using AzurLaneModManager.AzurLaneFiles;
using AzurLaneModManager.DesktopApp.ModEditing.Details;
using AzurLaneModManager.Mods.Files;
using AzurLaneModManager.Mods;
using AzurLaneModManager.Mods.Classification;
using AzurLaneModManager.Tests.Support.ShipsAndCharacters;
using AzurLaneModManager.ShipsAndCharacters;

namespace AzurLaneModManager.DesktopApp.ModEditing.Tests;

public sealed class EditedModKindTests
{
    private readonly ModCategoryClassifier _categoryClassifier = new ModCategoryClassifier();
    private readonly ShipOrCharacterFinder _shipFinder = CreateFinder(TestShipsAndCharacters.CreateService());
    private readonly SkinAnimationClassifier _animationClassifier = new SkinAnimationClassifier();

    [Fact]
    public void ABundleOfAnotherTypeThanTheModsIsRefused()
    {
        EditedModDetails details = new EditedModDetails(CreateMod(ModConstants.Categories.Skin, [TestShips.Belfast], "AssetBundles/painting/beierfasite_2"));

        details.AddFile(Path.Combine("Downloads", "login"), "loadingbg/login", _categoryClassifier);

        EditedModFile file = details.Files[^1];
        Assert.Equal(EditedModFileProblem.OtherKind, file.Problem);
        Assert.Null(file.TargetPath);
        Assert.Equal([ModFilesProblem.UnusableFiles], details.FindFileProblems());
    }

    [Fact]
    public void ALoadingScreenTakesLoadingBackgroundsButNeitherSkinsNorLoginScreens()
    {
        EditedModDetails details = new EditedModDetails(CreateMod(ModConstants.Categories.LoadingScreen, [], "AssetBundles/loadingbg/bg_1"));

        details.AddFile(Path.Combine("Downloads", "bg_2"), "loadingbg/bg_2", _categoryClassifier);
        EditedModFile loadingBackground = details.Files[^1];
        details.AddFile(Path.Combine("Downloads", "beierfasite_2"), "painting/beierfasite_2", _categoryClassifier);
        EditedModFile skinFile = details.Files[^1];
        details.AddFile(Path.Combine("Downloads", "login_260924"), "loadingbg/login_260924", _categoryClassifier);
        EditedModFile loginFile = details.Files[^1];

        Assert.Null(loadingBackground.Problem);
        Assert.Equal("AssetBundles/loadingbg/bg_2", loadingBackground.TargetPath);
        Assert.Equal(EditedModFileProblem.OtherKind, skinFile.Problem);
        Assert.Equal(EditedModFileProblem.OtherKind, loginFile.Problem);
    }

    [Fact]
    public void AFactionLoadingScreenTakesFactionLoadingScreensButNoLoadingBackgrounds()
    {
        EditedModDetails details = new EditedModDetails(CreateMod(ModConstants.Categories.FactionLoadingScreen, [], "AssetBundles/newloading/loading_01"));

        details.AddFile(Path.Combine("Downloads", "loading_02"), "newloading/loading_02", _categoryClassifier);
        EditedModFile factionFile = details.Files[^1];
        details.AddFile(Path.Combine("Downloads", "bg_2"), "loadingbg/bg_2", _categoryClassifier);
        EditedModFile loadingBackground = details.Files[^1];

        Assert.Null(factionFile.Problem);
        Assert.Equal("AssetBundles/newloading/loading_02", factionFile.TargetPath);
        Assert.Equal(EditedModFileProblem.OtherKind, loadingBackground.Problem);
    }

    // Its files go where a skin's go; it stays a character painting, even with a bundle named after a known skin.
    [Fact]
    public void ACharacterPaintingTakesASkinsBundlesAndStaysACharacterPainting()
    {
        EditedModDetails details = new EditedModDetails(CreateMod(ModConstants.Categories.CharacterPainting, [], "AssetBundles/painting/linghangyuan1_1"));

        details.AddFile(Path.Combine("Downloads", "beierfasite_2"), "painting/beierfasite_2", _categoryClassifier);
        bool found = details.FindShips(_shipFinder);

        Assert.Null(details.Files[^1].Problem);
        Assert.False(found);
        Assert.Equal(ModConstants.Categories.CharacterPainting, details.Category);
        Assert.DoesNotContain(ModDetailsField.Category, details.FindChanges());
    }

    [Fact]
    public void ACharacterPaintingsAnimationFollowsItsFiles()
    {
        EditedModDetails details = new EditedModDetails(CreateMod(ModConstants.Categories.CharacterPainting, [], "AssetBundles/painting/linghangyuan1_1"));

        details.AddFile(Path.Combine("Downloads", "linghangyuan1_1"), "spinepainting/linghangyuan1_1", _categoryClassifier);
        details.ClassifyAnimation(_animationClassifier);

        Assert.Equal(ModConstants.SkinSubCategories.Dynamic, details.SubCategory);
    }

    [Fact]
    public void ABundleNoTypeClaimsIsRefusedAsNotSupportedYet()
    {
        EditedModDetails details = new EditedModDetails(CreateMod(ModConstants.Categories.Skin, [TestShips.Belfast], "AssetBundles/painting/beierfasite_2"));

        details.AddFile(Path.Combine("Downloads", "background1"), "bg/background1", _categoryClassifier);

        EditedModFile file = details.Files[^1];
        Assert.Equal(EditedModFileProblem.UnsupportedKind, file.Problem);
        Assert.Null(file.TargetPath);
        Assert.Equal([ModFilesProblem.UnusableFiles], details.FindFileProblems());
    }

    [Fact]
    public void ARefusedBundleReplacesNoFileOfTheMod()
    {
        EditedModDetails details = new EditedModDetails(CreateMod(ModConstants.Categories.Skin, [TestShips.Belfast], "AssetBundles/painting/beierfasite_2"));

        details.AddFile(Path.Combine("Downloads", "beierfasite_2"), "bg/beierfasite_2", _categoryClassifier);

        Assert.False(Assert.Single(details.Files, file => file.TargetPath == "AssetBundles/painting/beierfasite_2").IsReplaced);
    }

    [Fact]
    public void ASkinWithoutAShipGetsTheOneItsBundlesName()
    {
        EditedModDetails details = new EditedModDetails(CreateMod(ModConstants.Categories.Skin, [], "AssetBundles/painting/lituoliao_5"));

        bool found = details.FindShips(_shipFinder);

        Assert.True(found);
        Assert.Equal([TestShips.Littorio], details.ShipOrCharacterIds);
    }

    [Fact]
    public void ASkinWithAShipKeepsIt()
    {
        EditedModDetails details = new EditedModDetails(CreateMod(ModConstants.Categories.Skin, [TestShips.Belfast], "AssetBundles/painting/lituoliao_5"));

        bool found = details.FindShips(_shipFinder);

        Assert.False(found);
        Assert.Equal([TestShips.Belfast], details.ShipOrCharacterIds);
    }

    [Fact]
    public void AModThatIsNoSkinGetsNoShipFromItsBundles()
    {
        EditedModDetails details = new EditedModDetails(CreateMod(ModConstants.Categories.LoadingScreen, [], "AssetBundles/loadingbg/lituoliao_5"));

        bool found = details.FindShips(_shipFinder);

        Assert.False(found);
        Assert.Empty(details.ShipOrCharacterIds);
    }

    [Fact]
    public void AnUnusableFileDoesNotNameAShip()
    {
        EditedModDetails details = new EditedModDetails(CreateMod(ModConstants.Categories.Skin, [], "AssetBundles/painting/unknown_1"));
        details.AddUnusableFile(Path.Combine("Downloads", "lituoliao_5"), EditedModFileProblem.NotBundle);

        bool found = details.FindShips(_shipFinder);

        Assert.False(found);
        Assert.Empty(details.ShipOrCharacterIds);
    }

    [Fact]
    public void ASkinsAnimationFollowsTheFilesAddedAndRemoved()
    {
        EditedModDetails details = new EditedModDetails(CreateMod(ModConstants.Categories.Skin, [TestShips.Belfast], "AssetBundles/painting/beierfasite_2"));

        details.AddFile(Path.Combine("Downloads", "beierfasite_2"), "live2d/beierfasite_2", _categoryClassifier);
        details.ClassifyAnimation(_animationClassifier);
        string? withLive2D = details.SubCategory;
        details.RemoveFile(details.Files[^1]);
        details.ClassifyAnimation(_animationClassifier);

        Assert.Equal(ModConstants.SkinSubCategories.Live2D, withLive2D);
        Assert.Equal(ModConstants.SkinSubCategories.Static, details.SubCategory);
        Assert.DoesNotContain(ModDetailsField.SubCategory, details.FindChanges());
    }

    [Fact]
    public void ARefusedFileDoesNotAnimateASkin()
    {
        EditedModDetails details = new EditedModDetails(CreateMod(ModConstants.Categories.Skin, [TestShips.Belfast], "AssetBundles/painting/beierfasite_2"));
        details.AddUnusableFile(Path.Combine("Mods", "live2d", "beierfasite_2"), EditedModFileProblem.Damaged);

        details.ClassifyAnimation(_animationClassifier);

        Assert.Equal(ModConstants.SkinSubCategories.Static, details.SubCategory);
    }

    [Fact]
    public void AModThatIsNoSkinGetsNoAnimation()
    {
        EditedModDetails details = new EditedModDetails(CreateMod(ModConstants.Categories.LoadingScreen, [], "AssetBundles/loadingbg/bg_1"));

        details.AddFile(Path.Combine("Downloads", "bg_2"), "loadingbg/bg_2", _categoryClassifier);
        details.ClassifyAnimation(_animationClassifier);

        Assert.Null(details.SubCategory);
    }

    private static Mod CreateMod(string category, List<int> shipIds, string targetPath) =>
        new Mod
        {
            Id = Guid.NewGuid(),
            Name = "A mod",
            Category = category,
            SubCategory = ModConstants.AnimatedCategories.Contains(category) ? ModConstants.SkinSubCategories.Static : null,
            ShipOrCharacterIds = shipIds,
            Files = [new ModFile { Id = Guid.NewGuid(), TargetPath = targetPath }]
        };

    private static ShipOrCharacterFinder CreateFinder(ShipAndCharacterService shipAndCharacterService) =>
        new ShipOrCharacterFinder(new PaintingGroupFinder(new BundleNameParser(), shipAndCharacterService), shipAndCharacterService);
}
