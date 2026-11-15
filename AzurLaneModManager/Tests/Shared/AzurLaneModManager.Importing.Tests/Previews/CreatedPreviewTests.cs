using AzurLaneModManager.Importing.Models.Planning;
using AzurLaneModManager.Importing.Planning;
using AzurLaneModManager.Importing.Tests.Support;
using AzurLaneModManager.Tests.Support.ShipsAndCharacters;

namespace AzurLaneModManager.Importing.Tests.Previews;

/// <summary>
/// A proposed mod without a preview takes one created from its bundles (user, 2026-10-22): it is the mod's preview from then on, uploaded with it, and known to be created.
/// </summary>
public sealed class CreatedPreviewTests
{
    [Fact]
    public void ACreatedPreviewBecomesTheModsPreview()
    {
        using DirectoryTreeBuilder tree = new DirectoryTreeBuilder()
            .Bundle("Belfast Maid/painting/beierfasite_2");
        ProposedMod mod = Assert.Single(new ImportPlanner().Plan(tree.RootPath, TestShipsAndCharacters.Index, null, TestContext.Current.CancellationToken).Mods);
        string previewPath = Path.Combine(tree.RootPath, "created.png");

        bool wasPreviewCreated = mod.IsPreviewCreated;
        mod.UseCreatedPreview(previewPath);

        Assert.False(wasPreviewCreated);
        Assert.Equal(previewPath, mod.PreviewImagePath);
        Assert.True(mod.IsPreviewCreated);
        Assert.True(mod.ModDraft.HasPreviewImage);
    }

    // A mod's own preview is what the user gave it; nothing created replaces it.
    [Fact]
    public void AModWithAPreviewOfItsOwnTakesNoCreatedOne()
    {
        using DirectoryTreeBuilder tree = new DirectoryTreeBuilder()
            .Bundle("Belfast Maid/painting/beierfasite_2")
            .Image("Belfast Maid/p.png");
        ProposedMod mod = Assert.Single(new ImportPlanner().Plan(tree.RootPath, TestShipsAndCharacters.Index, null, TestContext.Current.CancellationToken).Mods);

        Assert.Throws<InvalidOperationException>(() => mod.UseCreatedPreview(Path.Combine(tree.RootPath, "created.png")));
    }
}
