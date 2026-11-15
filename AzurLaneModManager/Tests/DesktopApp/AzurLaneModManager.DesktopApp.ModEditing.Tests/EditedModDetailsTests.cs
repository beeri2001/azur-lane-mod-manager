using AzurLaneModManager.DesktopApp.ModEditing.Details;
using AzurLaneModManager.Mods.Files;
using AzurLaneModManager.Mods;
using AzurLaneModManager.Mods.Classification;
using AzurLaneModManager.Mods.Edits;
using AzurLaneModManager.Mods.Previews;
using AzurLaneModManager.Tests.Support.ShipsAndCharacters;

namespace AzurLaneModManager.DesktopApp.ModEditing.Tests;

public sealed class EditedModDetailsTests
{
    private readonly ModCategoryClassifier _categoryClassifier = new ModCategoryClassifier();

    [Fact]
    public void HasNoChangesUntilADetailIsChanged()
    {
        EditedModDetails details = new EditedModDetails(CreateMod());

        Assert.Empty(details.FindChanges());
    }

    [Fact]
    public void NamesEveryChangedDetailInOrder()
    {
        EditedModDetails details = new EditedModDetails(CreateMod());

        details.Authors.Add("Someone else");
        details.Description = "Changed";
        details.Name = "Belfast · Maid 2";
        details.SubCategory = ModConstants.SkinSubCategories.Static;

        Assert.Equal([ModDetailsField.Name, ModDetailsField.SubCategory, ModDetailsField.Description, ModDetailsField.Authors], details.FindChanges());
    }

    [Fact]
    public void SpacesAroundAndAnEmptyValueAreNoChange()
    {
        EditedModDetails details = new EditedModDetails(CreateMod());

        details.Name = "  Belfast · Maid ";
        details.Source = "   ";

        Assert.Empty(details.FindChanges());
    }

    [Fact]
    public void OtherShipsAreAChangeAndAreSentInTheirOrder()
    {
        EditedModDetails details = new EditedModDetails(CreateMod());

        details.ShipOrCharacterIds = [TestShips.Takao, TestShips.Belfast];

        Assert.Equal([ModDetailsField.ShipsOrCharacters], details.FindChanges());
        Assert.Equal([TestShips.Takao, TestShips.Belfast], details.ToEditStart().ShipOrCharacterIds);
    }

    [Fact]
    public void AnEditStartSendsTheDetailsAndKeepsTheFilesAndThePreview()
    {
        Mod mod = CreateMod();
        EditedModDetails details = new EditedModDetails(mod);
        details.Name = " New name ";
        details.ShipOrCharacterIds = [];
        details.Source = " https://example.org/mod ";
        details.Category = ModConstants.Categories.LoadingScreen;
        details.SubCategory = null;

        ModEditStart start = details.ToEditStart();

        Assert.Equal("New name", start.Name);
        Assert.Empty(start.ShipOrCharacterIds);
        Assert.Equal("https://example.org/mod", start.Source);
        Assert.Equal(ModConstants.Categories.LoadingScreen, start.Category);
        Assert.Null(start.SubCategory);
        Assert.Equal(["AssetBundles/live2d/beierfasite_2", "AssetBundles/painting/beierfasite_2_tex"], start.KeptFilePaths);
        Assert.Empty(start.UploadedFilePaths);
        Assert.Equal(ModPreviewChange.Keep, start.PreviewChange);
    }

    [Fact]
    public void EditingTheCopyLeavesTheModAsItWas()
    {
        Mod mod = CreateMod();
        EditedModDetails details = new EditedModDetails(mod);

        details.Authors.Clear();

        Assert.Equal(["Someone"], mod.Authors);
    }

    [Fact]
    public void ABundleGoesToTheGamePathItNamesWhateverItIsCalled()
    {
        EditedModDetails details = new EditedModDetails(CreateMod());
        string sourcePath = Path.Combine("Downloads", "renamed_icon");

        details.AddFile(sourcePath, "shipyardicon/beierfasite_2", _categoryClassifier);

        EditedModFile file = details.Files[^1];
        Assert.True(file.IsAdded);
        Assert.Equal("AssetBundles/shipyardicon/beierfasite_2", file.TargetPath);
        Assert.Equal(sourcePath, file.SourcePath);
        Assert.True(file.IsNamedOtherwise);
    }

    [Fact]
    public void ABundleNamingTheGamePathOfAModsFileReplacesIt()
    {
        EditedModDetails details = new EditedModDetails(CreateMod());

        details.AddFile(Path.Combine("Mods", "live2d", "beierfasite_2"), "live2d/beierfasite_2", _categoryClassifier);

        EditedModFile file = Assert.Single(details.Files, file => file.FileName == "beierfasite_2");
        Assert.True(file.IsReplaced);
        Assert.False(file.IsNamedOtherwise);
        Assert.Equal(2, details.Files.Count);
        Assert.Equal([ModDetailsField.Files], details.FindChanges());
    }

    // The mod server ignores letter case in game paths, so the bundle's own spelling finds the mod's file.
    [Fact]
    public void ABundleNamingTheGamePathInOtherLetterCaseReplacesTheModsFile()
    {
        EditedModDetails details = new EditedModDetails(CreateMod());

        details.AddFile(Path.Combine("Downloads", "beierfasite_2"), "Live2D/beierfasite_2", _categoryClassifier);

        Assert.Equal(2, details.Files.Count);
        Assert.True(Assert.Single(details.Files, file => file.FileName == "beierfasite_2").IsReplaced);
    }

    [Fact]
    public void TheBundlesGamePathCountsOverTheGameDirectoryTheFileIsIn()
    {
        EditedModDetails details = new EditedModDetails(CreateMod());

        details.AddFile(Path.Combine("Mods", "painting", "beierfasite_2"), "live2d/beierfasite_2", _categoryClassifier);

        EditedModFile file = Assert.Single(details.Files, file => file.FileName == "beierfasite_2");
        Assert.Equal("AssetBundles/live2d/beierfasite_2", file.TargetPath);
        Assert.True(file.IsReplaced);
        Assert.True(file.IsNamedOtherwise);
    }

    // Outside a game directory the name is all the file says, and here it agrees with the bundle.
    [Fact]
    public void ABundleWithItsOwnNameOutsideAGameDirectoryIsNotNamedOtherwise()
    {
        EditedModDetails details = new EditedModDetails(CreateMod());

        details.AddFile(Path.Combine("Downloads", "beierfasite_2_n"), "painting/beierfasite_2_n", _categoryClassifier);

        EditedModFile file = details.Files[^1];
        Assert.Equal("AssetBundles/painting/beierfasite_2_n", file.TargetPath);
        Assert.False(file.IsNamedOtherwise);
    }

    // Extra words after a game directory's name, as the importer allows them: "shipyardicon (new)" is shipyardicon.
    [Fact]
    public void ABundleInItsGameDirectoryWithExtraWordsIsNotNamedOtherwise()
    {
        EditedModDetails details = new EditedModDetails(CreateMod());

        details.AddFile(Path.Combine("Mods", "shipyardicon (new)", "beierfasite_2"), "shipyardicon/beierfasite_2", _categoryClassifier);

        EditedModFile file = details.Files[^1];
        Assert.Equal("AssetBundles/shipyardicon/beierfasite_2", file.TargetPath);
        Assert.False(file.IsNamedOtherwise);
        Assert.Empty(details.FindFileProblems());
    }

    [Fact]
    public void ABundleThatNamesNoGameDirectoryIsDamaged()
    {
        EditedModDetails details = new EditedModDetails(CreateMod());

        details.AddFile(Path.Combine("Downloads", "beierfasite_2"), "beierfasite_2", _categoryClassifier);

        Assert.Equal(EditedModFileProblem.Damaged, details.Files[^1].Problem);
        Assert.Equal([ModFilesProblem.UnusableFiles], details.FindFileProblems());
    }

    [Fact]
    public void AnUnusableFileIsListedAndKeepsTheFilesFromBeingSavedUntilItIsRemoved()
    {
        EditedModDetails details = new EditedModDetails(CreateMod());

        details.AddUnusableFile(Path.Combine("Mods", "live2d", "beierfasite_2"), EditedModFileProblem.Damaged);

        EditedModFile file = details.Files[^1];
        Assert.Equal(3, details.Files.Count);
        Assert.Equal(EditedModFileProblem.Damaged, file.Problem);
        Assert.False(Assert.Single(details.Files, file => file.TargetPath == "AssetBundles/live2d/beierfasite_2").IsReplaced);
        Assert.Equal([ModFilesProblem.UnusableFiles], details.FindFileProblems());
        Assert.Throws<InvalidOperationException>(details.ToEditStart);

        details.RemoveFile(file);

        Assert.Empty(details.FindFileProblems());
    }

    [Fact]
    public void AModWithoutFilesCannotBeSaved()
    {
        EditedModDetails details = new EditedModDetails(CreateMod());

        foreach (EditedModFile file in details.Files.ToList())
            details.RemoveFile(file);

        Assert.Equal([ModFilesProblem.FilesMissing], details.FindFileProblems());
        Assert.Equal([ModDetailsField.Files], details.FindChanges());
    }

    [Fact]
    public void AnEditStartKeepsTheUnchangedFilesSendsTheNewOnesAndLeavesOutTheRemovedOnes()
    {
        Mod mod = CreateMod();
        mod.HasPreviewImage = true;
        EditedModDetails details = new EditedModDetails(mod);
        string previewPath = Path.Combine("Mods", "preview.png");

        details.RemoveFile(details.Files[1]);
        details.AddFile(Path.Combine("Mods", "new_live2d"), "live2d/beierfasite_2", _categoryClassifier);
        details.AddFile(Path.Combine("Mods", "paintingface", "beierfasite_2"), "paintingface/beierfasite_2", _categoryClassifier);
        details.ReplacePreview(previewPath);

        ModEditStart start = details.ToEditStart();

        Assert.Empty(start.KeptFilePaths);
        Assert.Equal(["AssetBundles/live2d/beierfasite_2", "AssetBundles/paintingface/beierfasite_2"], start.UploadedFilePaths);
        Assert.Equal(ModPreviewChange.Replace, start.PreviewChange);
        Assert.Equal(previewPath, details.PreviewSourcePath);
        Assert.Equal([ModDetailsField.Files, ModDetailsField.Preview], details.FindChanges());
    }

    [Fact]
    public void AnEditStartKeepsThePreviewsPlacementUntilThePreviewChanges()
    {
        Mod mod = CreateMod();
        mod.HasPreviewImage = true;
        mod.PreviewPlacement = new ModPreviewPlacement { CardCenterX = 0.2, CardCenterY = 0.7, CardZoom = 2, DetailsZoom = 1.5 };
        EditedModDetails details = new EditedModDetails(mod);
        details.Description = "Changed";

        ModPreviewPlacement keptPlacement = details.ToEditStart().PreviewPlacement;
        details.ReplacePreview(Path.Combine("Mods", "preview.png"));
        ModEditStart replacingStart = details.ToEditStart();

        Assert.Equal((0.2, 0.7, 2.0, 1.5), (keptPlacement.CardCenterX, keptPlacement.CardCenterY, keptPlacement.CardZoom, keptPlacement.DetailsZoom));
        ModPreviewPlacement newPlacement = replacingStart.PreviewPlacement;
        Assert.Equal((0.5, 0.5, 1.0, 1.0), (newPlacement.CardCenterX, newPlacement.CardCenterY, newPlacement.CardZoom, newPlacement.DetailsZoom));
        Assert.Equal(ModPreviewChange.Keep, replacingStart.CardImageChange);
    }

    [Fact]
    public void RemovingThePreviewOfAModWithoutOneIsNoChange()
    {
        EditedModDetails details = new EditedModDetails(CreateMod());

        details.ReplacePreview(Path.Combine("Mods", "preview.png"));
        details.RemovePreview();

        Assert.Equal(ModPreviewChange.Keep, details.PreviewChange);
        Assert.False(details.HasPreview);
        Assert.Empty(details.FindChanges());
    }

    [Fact]
    public void KeepsTheUnusedFilesWithoutNamingThemInTheEdit()
    {
        EditedModDetails details = new EditedModDetails(CreateModWithUnusedFiles());

        ModEditStart start = details.ToEditStart();

        Assert.Equal(["notes/README.txt", "p.png"], details.UnusedFiles.Select(file => file.Path));
        Assert.All(details.UnusedFiles, file => Assert.Null(file.SourcePath));
        Assert.Empty(details.FindChanges());
        Assert.Empty(start.RemovedUnusedFilePaths);
        Assert.Empty(start.UploadedUnusedFilePaths);
    }

    [Fact]
    public void AddsAnUnusedFileByItsNameAndReplacesTheOneOfTheSameName()
    {
        EditedModDetails details = new EditedModDetails(CreateModWithUnusedFiles());
        string replacementPath = Path.Combine("Downloads", "P.PNG");
        string addedPath = Path.Combine("Downloads", "source.zip");

        details.AddUnusedFile(replacementPath);
        details.AddUnusedFile(addedPath);
        ModEditStart start = details.ToEditStart();

        Assert.Equal(["notes/README.txt", "p.png", "source.zip"], details.UnusedFiles.Select(file => file.Path));
        EditedUnusedFile replaced = details.UnusedFiles[1];
        Assert.True(replaced.IsReplaced);
        Assert.Equal(replacementPath, replaced.SourcePath);
        EditedUnusedFile added = details.UnusedFiles[2];
        Assert.True(added.IsAdded);
        Assert.Equal(addedPath, added.SourcePath);
        Assert.Equal([ModDetailsField.UnusedFiles], details.FindChanges());
        Assert.Empty(start.RemovedUnusedFilePaths);
        Assert.Equal(["p.png", "source.zip"], start.UploadedUnusedFilePaths);
    }

    [Fact]
    public void RemovesTheModsUnusedFilesAndForgetsAnAddedOne()
    {
        EditedModDetails details = new EditedModDetails(CreateModWithUnusedFiles());
        details.AddUnusedFile(Path.Combine("Downloads", "source.zip"));

        details.RemoveUnusedFile(details.UnusedFiles[0]);
        details.RemoveUnusedFile(details.UnusedFiles[^1]);
        ModEditStart start = details.ToEditStart();

        Assert.Equal(["p.png"], details.UnusedFiles.Select(file => file.Path));
        Assert.Equal([ModDetailsField.UnusedFiles], details.FindChanges());
        Assert.Equal(["notes/README.txt"], start.RemovedUnusedFilePaths);
        Assert.Empty(start.UploadedUnusedFilePaths);
    }

    [Fact]
    public void AddingAnUnusedFileAgainAfterRemovingItReplacesIt()
    {
        EditedModDetails details = new EditedModDetails(CreateModWithUnusedFiles());
        string sourcePath = Path.Combine("Downloads", "p.png");

        details.RemoveUnusedFile(details.UnusedFiles[1]);
        details.AddUnusedFile(sourcePath);
        ModEditStart start = details.ToEditStart();

        EditedUnusedFile file = Assert.Single(details.UnusedFiles, unusedFile => unusedFile.Path == "p.png");
        Assert.True(file.IsReplaced);
        Assert.Equal(sourcePath, file.SourcePath);
        Assert.Empty(start.RemovedUnusedFilePaths);
        Assert.Equal(["p.png"], start.UploadedUnusedFilePaths);
    }

    private static Mod CreateMod() =>
        new Mod
        {
            Id = Guid.NewGuid(),
            Name = "Belfast · Maid",
            Description = "Belfast in her maid outfit.",
            Authors = ["Someone"],
            Category = ModConstants.Categories.Skin,
            SubCategory = ModConstants.SkinSubCategories.Live2D,
            ShipOrCharacterIds = [TestShips.Belfast],
            Files =
            [
                new ModFile { Id = Guid.NewGuid(), TargetPath = "AssetBundles/live2d/beierfasite_2" },
                new ModFile { Id = Guid.NewGuid(), TargetPath = "AssetBundles/painting/beierfasite_2_tex" }
            ]
        };

    private static Mod CreateModWithUnusedFiles()
    {
        Mod mod = CreateMod();
        mod.UnusedFiles =
        [
            new ModUnusedFile { Id = Guid.NewGuid(), ModId = mod.Id, Path = "notes/README.txt", ContentHash = "aa", ContentLength = 12 },
            new ModUnusedFile { Id = Guid.NewGuid(), ModId = mod.Id, Path = "p.png", ContentHash = "bb", ContentLength = 3400 }
        ];

        return mod;
    }
}
