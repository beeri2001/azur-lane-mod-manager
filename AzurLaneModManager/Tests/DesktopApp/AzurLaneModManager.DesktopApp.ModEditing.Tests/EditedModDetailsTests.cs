using AzurLaneModManager.AzurLaneFiles;
using AzurLaneModManager.Mods;

namespace AzurLaneModManager.DesktopApp.ModEditing.Tests;

public sealed class EditedModDetailsTests
{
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

        details.Tags.Add("maid");
        details.Description = "Changed";
        details.Name = "Belfast · Maid 2";
        details.SubCategory = ModConstants.SkinSubCategories.Static;

        Assert.Equal([ModDetailsField.Name, ModDetailsField.SubCategory, ModDetailsField.Description, ModDetailsField.Tags], details.FindChanges());
    }

    [Fact]
    public void SpacesAroundAndAnEmptyValueAreNoChange()
    {
        EditedModDetails details = new EditedModDetails(CreateMod());

        details.Name = "  Belfast · Maid ";
        details.CharacterOrShip = " Belfast";
        details.Source = "   ";

        Assert.Empty(details.FindChanges());
    }

    [Fact]
    public void AnEditStartSendsTheDetailsAndKeepsTheFilesAndThePreview()
    {
        Mod mod = CreateMod();
        EditedModDetails details = new EditedModDetails(mod);
        details.Name = " New name ";
        details.CharacterOrShip = "";
        details.Source = " https://example.org/mod ";
        details.Category = ModConstants.Categories.LoadingScreen;
        details.SubCategory = null;

        ModEditStart start = details.ToEditStart();

        Assert.Equal("New name", start.Name);
        Assert.Null(start.CharacterOrShip);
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

        details.Tags.Add("maid");
        details.Authors.Clear();

        Assert.Equal(["royal navy"], mod.Tags);
        Assert.Equal(["Someone"], mod.Authors);
    }

    [Fact]
    public void AFileFromAGameDirectoryReplacesTheModsFileWithItsPath()
    {
        EditedModDetails details = new EditedModDetails(CreateMod());
        string sourcePath = Path.Combine("Mods", "Belfast", "Live2D", "beierfasite_2");

        details.AddFile(sourcePath);

        EditedModFile file = Assert.Single(details.Files, file => file.FileName == "beierfasite_2");
        Assert.True(file.IsReplaced);
        Assert.Equal(sourcePath, file.SourcePath);
        Assert.Equal(2, details.Files.Count);
        Assert.Equal([ModDetailsField.Files], details.FindChanges());
    }

    [Fact]
    public void AFileFromAGameDirectoryWithExtraWordsIsAddedToThatGameDirectory()
    {
        EditedModDetails details = new EditedModDetails(CreateMod());

        details.AddFile(Path.Combine("Mods", "shipyardicon (new)", "beierfasite_2"));

        EditedModFile file = details.Files[^1];
        Assert.True(file.IsAdded);
        Assert.Equal("AssetBundles/shipyardicon/beierfasite_2", file.TargetPath);
        Assert.Empty(details.FindFileProblems());
    }

    [Fact]
    public void AFileFromElsewhereGoesWhereTheOnlyFileWithItsNameIs()
    {
        EditedModDetails details = new EditedModDetails(CreateMod());

        details.AddFile(Path.Combine("Downloads", "beierfasite_2_tex"));

        Assert.Equal(2, details.Files.Count);
        Assert.True(Assert.Single(details.Files, file => file.FileName == "beierfasite_2_tex").IsReplaced);
    }

    [Fact]
    public void AFileWhoseGameDirectoryIsNotKnownWaitsForTheUserToChooseOne()
    {
        Mod mod = CreateMod();
        mod.Files.Add(new ModFile { Id = Guid.NewGuid(), TargetPath = "AssetBundles/shipyardicon/beierfasite_2" });
        EditedModDetails details = new EditedModDetails(mod);

        details.AddFile(Path.Combine("Downloads", "beierfasite_2"));
        details.AddFile(Path.Combine("Downloads", "beierfasite_2_n"));

        Assert.Equal([ModFilesProblem.GameDirectoryMissing], details.FindFileProblems());
        Assert.Throws<InvalidOperationException>(details.ToEditStart);

        details.ChooseGameDirectory(AzurLaneFileConstants.BundleDirectories.Live2D);

        Assert.Empty(details.FindFileProblems());
        Assert.Equal(4, details.Files.Count);
        Assert.True(Assert.Single(details.Files, file => file.TargetPath == "AssetBundles/live2d/beierfasite_2").IsReplaced);
        Assert.True(Assert.Single(details.Files, file => file.TargetPath == "AssetBundles/live2d/beierfasite_2_n").IsAdded);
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
        details.ReplaceFile(details.Files[0], Path.Combine("Mods", "new_live2d"));
        details.AddFile(Path.Combine("Mods", "paintingface", "beierfasite_2"));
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

    private static Mod CreateMod() =>
        new Mod
        {
            Id = Guid.NewGuid(),
            Name = "Belfast · Maid",
            Description = "Belfast in her maid outfit.",
            Authors = ["Someone"],
            Category = ModConstants.Categories.Skin,
            SubCategory = ModConstants.SkinSubCategories.Live2D,
            CharacterOrShip = "Belfast",
            Tags = ["royal navy"],
            Files =
            [
                new ModFile { Id = Guid.NewGuid(), TargetPath = "AssetBundles/live2d/beierfasite_2" },
                new ModFile { Id = Guid.NewGuid(), TargetPath = "AssetBundles/painting/beierfasite_2_tex" }
            ]
        };
}
