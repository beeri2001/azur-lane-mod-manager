using System.Security.Cryptography;
using AzurLaneModManager.Importing.Models.Planning;
using AzurLaneModManager.Importing.Models.Reviewing;
using AzurLaneModManager.Importing.Planning;
using AzurLaneModManager.Importing.Tests.Support;
using AzurLaneModManager.Mods;
using AzurLaneModManager.Mods.MetadataFiles;
using AzurLaneModManager.Tests.Support.ShipsAndCharacters;

namespace AzurLaneModManager.Importing.Tests.Bundles;

/// <summary>
/// The user decided (2026-10-28): every file inside a mod's own directory that the import does not install becomes one of the mod's unused files, kept with it but
///  never installed; a file outside any mod's own directory belongs to no single mod and is still only left out.
/// The review keeps them per mod unless the user unticks it.
/// The plan's issues stay as they are: a kept file is still no game file.
/// </summary>
public sealed class UnusedFileTests
{
    private const string BelfastDirectory = "Belfast Maid";

    [Fact]
    public void KeepsEveryFileInAModsDirectoryThatIsNotInstalled()
    {
        using DirectoryTreeBuilder tree = new DirectoryTreeBuilder()
            .Bundle($"{BelfastDirectory}/painting/beierfasite_2")
            .File($"{BelfastDirectory}/painting/beierfasite_2_tex")
            .Image($"{BelfastDirectory}/p.png")
            .Text($"{BelfastDirectory}/readme.txt")
            .File($"{BelfastDirectory}/source.zip")
            .Image($"{BelfastDirectory}/screens/1.png");

        ImportPlan plan = new ImportPlanner().Plan(tree.RootPath, TestShipsAndCharacters.Index, null, TestContext.Current.CancellationToken);

        ImportPlanAssert.AssertEveryFileAccountedForOnce(tree, plan);
        ProposedMod mod = Assert.Single(plan.Mods);
        string[] expectedPaths = ["painting/beierfasite_2_tex", "readme.txt", "screens/1.png", "source.zip"];
        Assert.Equal(expectedPaths, mod.UnusedFilePaths);
        Assert.Equal(expectedPaths, mod.ModDraft.UnusedFilePaths);
        Assert.Equal([ManualReviewReason.FilesLeftOut], mod.ManualReviewReasons);
        Assert.Equal(tree.GetFullPath($"{BelfastDirectory}/screens/1.png"), mod.GetUnusedFileSourcePath("screens/1.png"));
    }

    [Fact]
    public void AModWithNothingElseInItsDirectoryKeepsNoUnusedFiles()
    {
        using DirectoryTreeBuilder tree = new DirectoryTreeBuilder()
            .Bundle($"{BelfastDirectory}/painting/beierfasite_2")
            .Image($"{BelfastDirectory}/p.png");

        ImportPlan plan = new ImportPlanner().Plan(tree.RootPath, TestShipsAndCharacters.Index, null, TestContext.Current.CancellationToken);

        ProposedMod mod = Assert.Single(plan.Mods);
        Assert.Empty(mod.UnusedFilePaths);
        Assert.Empty(mod.ModDraft.UnusedFilePaths);
    }

    [Fact]
    public void AFileAtTheTopOfAModPackBelongsToNoMod()
    {
        using DirectoryTreeBuilder tree = new DirectoryTreeBuilder()
            .Text("readme.txt")
            .Bundle($"{BelfastDirectory}/painting/beierfasite_2")
            .Text($"{BelfastDirectory}/notes.txt")
            .Bundle("Takao Bunny/painting/gaoxiong_4");

        ImportPlan plan = new ImportPlanner().Plan(tree.RootPath, TestShipsAndCharacters.Index, null, TestContext.Current.CancellationToken);

        Assert.Equal(["notes.txt"], FindBySource(tree, plan, BelfastDirectory).UnusedFilePaths);
        Assert.Empty(FindBySource(tree, plan, "Takao Bunny").UnusedFilePaths);
    }

    [Fact]
    public void TheSkinsOfADumpKeepNoUnusedFiles()
    {
        const string DumpDirectory = "dump";
        using DirectoryTreeBuilder tree = new DirectoryTreeBuilder()
            .Bundle($"{DumpDirectory}/painting/aerbien_4")
            .Bundle($"{DumpDirectory}/painting/aerbien_4_tex")
            .Bundle($"{DumpDirectory}/painting/shi_2")
            .Bundle($"{DumpDirectory}/painting/shi_2_rw_tex")
            .Text($"{DumpDirectory}/readme.txt");

        ImportPlan plan = new ImportPlanner().Plan(tree.RootPath, TestShipsAndCharacters.Index, null, TestContext.Current.CancellationToken);

        Assert.True(plan.Mods.Count > 1);
        Assert.All(plan.Mods, mod => Assert.Empty(mod.UnusedFilePaths));
    }

    [Fact]
    public void ALooseBundleKeepsNoUnusedFiles()
    {
        using DirectoryTreeBuilder tree = new DirectoryTreeBuilder()
            .Bundle("beierfasite_2", "painting/beierfasite_2")
            .Text("readme.txt");

        ImportPlan plan = new ImportPlanner().Plan(tree.RootPath, TestShipsAndCharacters.Index, null, TestContext.Current.CancellationToken);

        ProposedMod mod = Assert.Single(plan.Mods);
        Assert.Equal(ModLayout.LooseBundle, mod.Layout);
        Assert.Empty(mod.UnusedFilePaths);
    }

    // A file next to the variants belongs to no single one of them.
    [Fact]
    public void EachVariantKeepsTheFilesInItsOwnDirectory()
    {
        using DirectoryTreeBuilder tree = new DirectoryTreeBuilder()
            .Bundle("Massachusetts Party Dress/v1/painting/masazhusai_3")
            .Image("Massachusetts Party Dress/v1/masazhusai_3_rw-pic.png")
            .Text("Massachusetts Party Dress/v1/notes.txt")
            .Bundle("Massachusetts Party Dress/v2/painting/masazhusai_3")
            .Image("Massachusetts Party Dress/v2/masazhusai_3-pic.png")
            .Image("Massachusetts Party Dress/cover.png");

        ImportPlan plan = new ImportPlanner().Plan(tree.RootPath, TestShipsAndCharacters.Index, null, TestContext.Current.CancellationToken);

        Assert.Equal(["notes.txt"], FindBySource(tree, plan, "Massachusetts Party Dress/v1").UnusedFilePaths);
        Assert.Empty(FindBySource(tree, plan, "Massachusetts Party Dress/v2").UnusedFilePaths);
    }

    // The base variant's directory holds the other variant's: those files are the other variant's.
    [Fact]
    public void TheBaseVariantKeepsNoneOfTheFilesOfAVariantInsideItsDirectory()
    {
        using DirectoryTreeBuilder tree = new DirectoryTreeBuilder()
            .Bundle("Ibuki Default/painting/yichui")
            .Bundle("Ibuki Default/shipyardicon/yichui")
            .Bundle("Ibuki Default/CNJP/painting/yichui")
            .Text("Ibuki Default/CNJP/readme.txt")
            .Image("Ibuki Default/p.png")
            .Text("Ibuki Default/notes.txt");

        ImportPlan plan = new ImportPlanner().Plan(tree.RootPath, TestShipsAndCharacters.Index, null, TestContext.Current.CancellationToken);

        Assert.Equal(["notes.txt"], FindBySource(tree, plan, "Ibuki Default").UnusedFilePaths);
        Assert.Equal(["readme.txt"], FindBySource(tree, plan, "Ibuki Default/CNJP").UnusedFilePaths);
    }

    // The user decided (2026-10-28): the mod that keeps the directory's name keeps its unused files too.
    [Fact]
    public void OfAModDirectorySplitByTypeTheModThatKeepsTheNameKeepsTheUnusedFiles()
    {
        using DirectoryTreeBuilder tree = new DirectoryTreeBuilder()
            .Bundle($"{BelfastDirectory}/painting/beierfasite_2")
            .Bundle($"{BelfastDirectory}/loadingbg/beierfasite_2")
            .Image($"{BelfastDirectory}/p.png")
            .Text($"{BelfastDirectory}/readme.txt");

        ImportPlan plan = new ImportPlanner().Plan(tree.RootPath, TestShipsAndCharacters.Index, null, TestContext.Current.CancellationToken);

        Assert.Equal(2, plan.Mods.Count);
        ProposedMod skin = Assert.Single(plan.Mods, mod => mod.ModDraft.Name == BelfastDirectory);
        ProposedMod splitOff = Assert.Single(plan.Mods, mod => mod.ModDraft.Name != BelfastDirectory);
        Assert.Equal(["readme.txt"], skin.UnusedFilePaths);
        Assert.Empty(splitOff.UnusedFilePaths);
    }

    // Not the metadata file and not the preview: the export writes those again.
    [Fact]
    public async Task AModInTheSuitesOwnFormatKeepsTheFilesItsMetadataFileDoesNotList()
    {
        using DirectoryTreeBuilder tree = new DirectoryTreeBuilder()
            .Bundle($"{BelfastDirectory}/painting/beierfasite_2")
            .Image($"{BelfastDirectory}/preview.png")
            .Bundle($"{BelfastDirectory}/painting/added_later")
            .Text($"{BelfastDirectory}/readme.txt");
        await WriteMetadataFileAsync(tree, BelfastDirectory, "painting/beierfasite_2");

        ImportPlan plan = new ImportPlanner().Plan(tree.RootPath, TestShipsAndCharacters.Index, null, TestContext.Current.CancellationToken);

        ProposedMod mod = Assert.Single(plan.Mods);
        Assert.Equal(ModLayout.MetadataFile, mod.Layout);
        Assert.Equal(["painting/added_later", "readme.txt"], mod.UnusedFilePaths);
    }

    [Fact]
    public void TheReviewKeepsTheUnusedFilesUntilTheUserUnticksIt()
    {
        using DirectoryTreeBuilder tree = new DirectoryTreeBuilder()
            .Bundle($"{BelfastDirectory}/painting/beierfasite_2")
            .Text($"{BelfastDirectory}/readme.txt");
        ProposedMod proposedMod = Assert.Single(new ImportPlanner().Plan(tree.RootPath, TestShipsAndCharacters.Index, null, TestContext.Current.CancellationToken).Mods);
        ReviewedMod mod = new ReviewedMod(proposedMod);

        Assert.True(mod.HasUnusedFiles);
        Assert.True(mod.KeepsUnusedFiles);

        mod.KeepsUnusedFiles = false;

        Assert.Empty(mod.Draft.UnusedFilePaths);
        Assert.Equal(["readme.txt"], proposedMod.UnusedFilePaths);

        mod.KeepsUnusedFiles = true;

        Assert.Equal(["readme.txt"], mod.Draft.UnusedFilePaths);
    }

    [Fact]
    public void ARestoredReviewKnowsWhetherTheUserKeptTheUnusedFiles()
    {
        using DirectoryTreeBuilder tree = new DirectoryTreeBuilder()
            .Bundle($"{BelfastDirectory}/painting/beierfasite_2")
            .Text($"{BelfastDirectory}/readme.txt");
        ProposedMod proposedMod = Assert.Single(new ImportPlanner().Plan(tree.RootPath, TestShipsAndCharacters.Index, null, TestContext.Current.CancellationToken).Mods);
        new ReviewedMod(proposedMod).KeepsUnusedFiles = false;

        ReviewedMod restored = ReviewedMod.Factory.Restore(proposedMod, isIncluded: true, isChecked: false);

        Assert.False(restored.KeepsUnusedFiles);
        Assert.Empty(restored.Draft.UnusedFilePaths);
    }

    [Fact]
    public void AReviewedModWithoutUnusedFilesHasNoneToKeep()
    {
        using DirectoryTreeBuilder tree = new DirectoryTreeBuilder()
            .Bundle($"{BelfastDirectory}/painting/beierfasite_2");
        ProposedMod proposedMod = Assert.Single(new ImportPlanner().Plan(tree.RootPath, TestShipsAndCharacters.Index, null, TestContext.Current.CancellationToken).Mods);

        ReviewedMod mod = new ReviewedMod(proposedMod);

        Assert.False(mod.HasUnusedFiles);
        Assert.Empty(mod.Draft.UnusedFilePaths);
    }

    private static ProposedMod FindBySource(DirectoryTreeBuilder tree, ImportPlan plan, string source) =>
        Assert.Single(plan.Mods, mod => tree.GetRelativePath(mod.SourcePath) == source);

    private static Task WriteMetadataFileAsync(DirectoryTreeBuilder tree, string modDirectory, string relativePath)
    {
        byte[] content = File.ReadAllBytes(tree.GetFullPath($"{modDirectory}/{relativePath}"));
        ModMetadataFile file = new ModMetadataFile
        {
            Name = "Belfast · Maid (exported)",
            Category = ModConstants.Categories.Skin,
            SubCategory = ModConstants.SkinSubCategories.Static,
            Files =
            [
                new ModMetadataFileEntry
                {
                    TargetPath = $"AssetBundles/{relativePath}",
                    ContentHash = Convert.ToHexStringLower(SHA256.HashData(content)),
                    ContentLength = content.Length
                }
            ],
            Preview = "preview.png"
        };

        return new ModMetadataFileWriter().WriteAsync(tree.GetFullPath(modDirectory), file, TestContext.Current.CancellationToken);
    }
}
