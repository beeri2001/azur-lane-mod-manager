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
