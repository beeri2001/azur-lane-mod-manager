using System.Security.Cryptography;
using AzurLaneModManager.Importing.Models.Planning;
using AzurLaneModManager.Importing.Models.Reviewing;
using AzurLaneModManager.Importing.Planning;
using AzurLaneModManager.Importing.Reviewing;
using AzurLaneModManager.Importing.Tests.Support;
using AzurLaneModManager.Mods;
using AzurLaneModManager.Mods.Drafts;
using AzurLaneModManager.Mods.MetadataFiles;
using AzurLaneModManager.Mods.Previews;
using AzurLaneModManager.Mods.Validation;
using AzurLaneModManager.Tests.Support.ShipsAndCharacters;

namespace AzurLaneModManager.Importing.Tests.Layouts;

/// <summary>
/// Mods exported in the suite's own format, a directory with the metadata file mod-metadata.almm.json in its root, which the importer recognizes and checks before
///  any other layout: the mod is what the file says, and every other file in the directory is left out.
/// </summary>
public sealed class OwnFormatTests
{
    private const string BelfastDirectory = "Belfast · Maid";
    private const string BelfastName = "Belfast · Maid (exported)";

    private readonly ModMetadataFileWriter _writer = new ModMetadataFileWriter();

    [Fact]
    public async Task AnExportedModIsReadAgainFromItsOwnDirectory()
    {
        using DirectoryTreeBuilder tree = new DirectoryTreeBuilder()
            .Bundle($"{BelfastDirectory}/painting/beierfasite_2")
            .Image($"{BelfastDirectory}/preview.png");
        ModMetadataFile file = CreateFile(tree, BelfastDirectory, "painting/beierfasite_2");
        await WriteAsync(tree, BelfastDirectory, file);

        ImportPlan plan = new ImportPlanner().Plan(tree.RootPath, TestShipsAndCharacters.Index, null, TestContext.Current.CancellationToken);

        Assert.Equal(tree.GetFullPath(BelfastDirectory), Assert.Single(plan.Mods).ReimportDirectoryPath);
    }

    [Fact]
    public async Task AnExportedModIsProposedAsItsMetadataFileDescribesIt()
    {
        using DirectoryTreeBuilder tree = new DirectoryTreeBuilder()
            .Bundle($"{BelfastDirectory}/painting/beierfasite_2")
            .Bundle($"{BelfastDirectory}/painting/beierfasite_2_tex")
            .Image($"{BelfastDirectory}/preview.png")
            .Bundle($"{BelfastDirectory}/painting/added_later")
            .Text($"{BelfastDirectory}/readme.txt");
        ModMetadataFile file = CreateFile(tree, BelfastDirectory, "painting/beierfasite_2", "painting/beierfasite_2_tex");
        await WriteAsync(tree, BelfastDirectory, file);

        ImportPlan plan = new ImportPlanner().Plan(tree.RootPath, TestShipsAndCharacters.Index, null, TestContext.Current.CancellationToken);

        ImportPlanAssert.Matches(tree, plan,
        [
            new ExpectedMod
            {
                Name = BelfastName,
                Category = ModConstants.Categories.Skin,
                SubCategory = ModConstants.SkinSubCategories.Static,
                ShipOrCharacterIds = [TestShips.Belfast],
                Layout = ModLayout.MetadataFile,
                Source = BelfastDirectory,
                Preview = $"{BelfastDirectory}/preview.png",
                Files =
                [
                    ($"{BelfastDirectory}/painting/beierfasite_2", "AssetBundles/painting/beierfasite_2"),
                    ($"{BelfastDirectory}/painting/beierfasite_2_tex", "AssetBundles/painting/beierfasite_2_tex")
                ]
            }
        ],
        [
            new ExpectedIssue($"{BelfastDirectory}/painting/added_later", ImportIssueKind.NotRecognized, ImportIssueReason.NotInMetadataFile),
            new ExpectedIssue($"{BelfastDirectory}/readme.txt", ImportIssueKind.NotRecognized, ImportIssueReason.NotInMetadataFile)
        ]);
        ModDraftStart draft = Assert.Single(plan.Mods).ModDraft;
        Assert.Equal("Served tea.", draft.Description);
        Assert.Equal(["Someone"], draft.Authors);
        Assert.Equal("https://example.org/belfast", draft.Source);
        Assert.Equal((0.25, 0.75, 1.5, 2.0), (draft.PreviewPlacement.CardCenterX, draft.PreviewPlacement.CardCenterY, draft.PreviewPlacement.CardZoom, draft.PreviewPlacement.DetailsZoom));
    }

    // The export writes a mod's unused files into its "unused" directory and lists them (user, 2026-10-28): they come back at their own paths.
    // A file the metadata file does not list is kept too, at its path in the mod's directory.
    [Fact]
    public async Task AnExportedModGetsItsUnusedFilesBack()
    {
        using DirectoryTreeBuilder tree = new DirectoryTreeBuilder()
            .Bundle($"{BelfastDirectory}/painting/beierfasite_2")
            .Image($"{BelfastDirectory}/preview.png")
            .Text($"{BelfastDirectory}/unused/notes/readme.txt")
            .Image($"{BelfastDirectory}/unused/p.png")
            .Text($"{BelfastDirectory}/extra.txt");
        ModMetadataFile file = CreateFile(tree, BelfastDirectory, "painting/beierfasite_2");
        file.UnusedFiles = [CreateUnusedEntry(tree, BelfastDirectory, "notes/readme.txt"), CreateUnusedEntry(tree, BelfastDirectory, "p.png")];
        await WriteAsync(tree, BelfastDirectory, file);

        ImportPlan plan = new ImportPlanner().Plan(tree.RootPath, TestShipsAndCharacters.Index, null, TestContext.Current.CancellationToken);

        IEnumerable<(string, ImportIssueKind, ImportIssueReason)> issueQuery =
            from issue in plan.Issues
            orderby issue.Path
            select (issue.Path, issue.Kind, issue.Reason);

        List<(string, ImportIssueKind, ImportIssueReason)> issues = issueQuery.ToList();

        ProposedMod mod = Assert.Single(plan.Mods);
        Assert.Equal(["extra.txt", "notes/readme.txt", "p.png"], mod.UnusedFilePaths);
        Assert.Equal(tree.GetFullPath($"{BelfastDirectory}/unused/notes/readme.txt"), Path.GetFullPath(mod.GetUnusedFileSourcePath("notes/readme.txt")));
        Assert.Equal(
        [
            (tree.GetFullPath($"{BelfastDirectory}/extra.txt"), ImportIssueKind.NotRecognized, ImportIssueReason.NotInMetadataFile),
            (tree.GetFullPath($"{BelfastDirectory}/unused/notes/readme.txt"), ImportIssueKind.Ignored, ImportIssueReason.UnusedInMetadataFile),
            (tree.GetFullPath($"{BelfastDirectory}/unused/p.png"), ImportIssueKind.Ignored, ImportIssueReason.UnusedInMetadataFile)
        ],
        issues);
    }

    // The user decided (2026-10-28): the type and the animation follow from the files, also in the suite's own format.
    [Fact]
    public async Task AnExportedModsTypeAndAnimationFollowFromItsFiles()
    {
        using DirectoryTreeBuilder tree = new DirectoryTreeBuilder()
            .Bundle($"{BelfastDirectory}/painting/beierfasite_2")
            .Bundle($"{BelfastDirectory}/live2d/beierfasite_2");
        ModMetadataFile file = CreateFile(tree, BelfastDirectory, "painting/beierfasite_2", "live2d/beierfasite_2");
        file.Category = ModConstants.Categories.LoadingScreen;
        file.SubCategory = null;
        await WriteAsync(tree, BelfastDirectory, file);

        ImportPlan plan = new ImportPlanner().Plan(tree.RootPath, TestShipsAndCharacters.Index, null, TestContext.Current.CancellationToken);

        ModDraftStart draft = Assert.Single(plan.Mods).ModDraft;
        Assert.Equal(ModConstants.Categories.Skin, draft.Category);
        Assert.Equal(ModConstants.SkinSubCategories.Live2D, draft.SubCategory);
        Assert.Empty(plan.Issues);
    }

    // Its files are a skin's, which a character painting holds: the user approved it as one before it was exported.
    [Fact]
    public async Task AnExportedCharacterPaintingStaysOneWithItsShips()
    {
        using DirectoryTreeBuilder tree = new DirectoryTreeBuilder()
            .Bundle("Navigator/painting/linghangyuan1_1");
        ModMetadataFile file = CreateFileWithoutPreview(tree, "Navigator", "painting/linghangyuan1_1", "Navigator");
        file.Category = ModConstants.Categories.CharacterPainting;
        file.ShipOrCharacterIds = [TestShips.Takao, TestShips.Atago];
        await WriteAsync(tree, "Navigator", file);

        ImportPlan plan = new ImportPlanner().Plan(tree.RootPath, TestShipsAndCharacters.Index, null, TestContext.Current.CancellationToken);

        ProposedMod mod = Assert.Single(plan.Mods);
        Assert.Equal(ModConstants.Categories.CharacterPainting, mod.ModDraft.Category);
        Assert.Equal(ModConstants.SkinSubCategories.Static, mod.ModDraft.SubCategory);
        Assert.Equal([TestShips.Takao, TestShips.Atago], mod.ModDraft.ShipOrCharacterIds);
        Assert.Empty(mod.ManualReviewReasons);
    }

    // A skin whose metadata file names no ship (written by hand, or exported before ships were saved by id) gets the ship its bundles name, which the user approves.
    [Fact]
    public async Task AnExportedSkinWithoutShipsGetsTheShipItsBundlesNameToApprove()
    {
        using DirectoryTreeBuilder tree = new DirectoryTreeBuilder()
            .Bundle($"{BelfastDirectory}/painting/beierfasite_2");
        ModMetadataFile file = CreateFileWithoutPreview(tree, BelfastDirectory, "painting/beierfasite_2", BelfastName);
        file.ShipOrCharacterIds = [];
        await WriteAsync(tree, BelfastDirectory, file);
        ImportReviewValidator validator = new ImportReviewValidator(new ModMetadataValidator());

        ProposedMod proposedMod = Assert.Single(new ImportPlanner().Plan(tree.RootPath, TestShipsAndCharacters.Index, null, TestContext.Current.CancellationToken).Mods);
        ReviewedMod mod = new ReviewedMod(proposedMod);
        ModReviewState stateBefore = validator.GetState(mod, validator.Validate([mod], []).Single());
        mod.IsChecked = true;
        ModReviewState stateAfter = validator.GetState(mod, validator.Validate([mod], []).Single());

        Assert.Equal([TestShips.Belfast], proposedMod.ModDraft.ShipOrCharacterIds);
        Assert.Equal(ModConstants.Categories.Skin, proposedMod.ModDraft.Category);
        Assert.Equal([ManualReviewReason.ShipFromBundles], mod.CheckReasons);
        Assert.Equal(ModReviewState.ToCheck, stateBefore);
        Assert.Equal(ModReviewState.Ready, stateAfter);
    }

    // Its bundles name no known skin either: it stays a skin without a ship, for the user to choose one, and is not taken for a character painting.
    [Fact]
    public async Task AnExportedSkinWithoutShipsWhoseBundlesNameNoneStaysWithout()
    {
        using DirectoryTreeBuilder tree = new DirectoryTreeBuilder()
            .Bundle("Navigator/painting/linghangyuan1_1");
        ModMetadataFile file = CreateFileWithoutPreview(tree, "Navigator", "painting/linghangyuan1_1", "Navigator");
        file.ShipOrCharacterIds = [];
        await WriteAsync(tree, "Navigator", file);

        ImportPlan plan = new ImportPlanner().Plan(tree.RootPath, TestShipsAndCharacters.Index, null, TestContext.Current.CancellationToken);

        ProposedMod mod = Assert.Single(plan.Mods);
        Assert.Equal(ModConstants.Categories.Skin, mod.ModDraft.Category);
        Assert.Empty(mod.ModDraft.ShipOrCharacterIds);
        Assert.Empty(mod.ManualReviewReasons);
    }

    [Fact]
    public async Task AListedFileNoTypeClaimsIsLeftOut()
    {
        using DirectoryTreeBuilder tree = new DirectoryTreeBuilder()
            .Bundle($"{BelfastDirectory}/painting/beierfasite_2")
            .Bundle($"{BelfastDirectory}/bg/bg_church", "bg/bg_church");
        await WriteAsync(tree, BelfastDirectory, CreateFile(tree, BelfastDirectory, "painting/beierfasite_2", "bg/bg_church"));

        ImportPlan plan = new ImportPlanner().Plan(tree.RootPath, TestShipsAndCharacters.Index, null, TestContext.Current.CancellationToken);

        ImportPlanAssert.AssertEveryFileAccountedForOnce(tree, plan);
        ProposedMod mod = Assert.Single(plan.Mods);
        Assert.Equal(["AssetBundles/painting/beierfasite_2"], mod.ModDraft.FilePaths);
        Assert.Contains(ManualReviewReason.FilesLeftOut, mod.ManualReviewReasons);
        ImportIssue issue = Assert.Single(plan.Issues);
        Assert.Equal(ImportIssueReason.UnsupportedKind, issue.Reason);
    }

    [Fact]
    public async Task AModPackOfExportedModsGivesEachOfItsMods()
    {
        using DirectoryTreeBuilder tree = new DirectoryTreeBuilder()
            .Bundle("Pack/Belfast/painting/beierfasite_2")
            .Bundle("Pack/Takao/painting/gaoxiong_4");
        await WriteAsync(tree, "Pack/Belfast", CreateFileWithoutPreview(tree, "Pack/Belfast", "painting/beierfasite_2", "Belfast"));
        await WriteAsync(tree, "Pack/Takao", CreateFileWithoutPreview(tree, "Pack/Takao", "painting/gaoxiong_4", "Takao"));

        ImportPlan plan = new ImportPlanner().Plan(tree.GetFullPath("Pack"), TestShipsAndCharacters.Index, null, TestContext.Current.CancellationToken);

        ImportPlanAssert.AssertEveryFileAccountedForOnce(tree, plan);
        Assert.Equal(["Belfast", "Takao"], plan.Mods.Select(mod => mod.ModDraft.Name));
        Assert.All(plan.Mods, mod => Assert.Equal(ModLayout.MetadataFile, mod.Layout));
        Assert.Empty(plan.Issues);
    }

    // The user decided (2026-10-20): a listed file that is missing is left out, one that changed is uploaded as it is now, and either asks for the user's check.
    [Fact]
    public async Task WhatChangedSinceTheExportIsAReasonForACheck()
    {
        using DirectoryTreeBuilder tree = new DirectoryTreeBuilder()
            .Bundle($"{BelfastDirectory}/painting/beierfasite_2")
            .Bundle($"{BelfastDirectory}/painting/beierfasite_2_tex")
            .Bundle($"{BelfastDirectory}/painting/beierfasite_2_n");
        ModMetadataFile file = CreateFile(tree, BelfastDirectory, "painting/beierfasite_2", "painting/beierfasite_2_tex", "painting/beierfasite_2_n");
        file.PreviewPlacement.CardZoom = ModPreviewPlacement.MaximumZoom + 1;
        await WriteAsync(tree, BelfastDirectory, file);
        File.Delete(tree.GetFullPath($"{BelfastDirectory}/painting/beierfasite_2_n"));
        File.AppendAllText(tree.GetFullPath($"{BelfastDirectory}/painting/beierfasite_2_tex"), "changed since the export");

        ImportPlan plan = new ImportPlanner().Plan(tree.RootPath, TestShipsAndCharacters.Index, null, TestContext.Current.CancellationToken);

        ImportPlanAssert.AssertEveryFileAccountedForOnce(tree, plan);
        ProposedMod mod = Assert.Single(plan.Mods);
        Assert.Equal([ManualReviewReason.ListedFileMissing, ManualReviewReason.ListedFileChanged, ManualReviewReason.PreviewMissing, ManualReviewReason.PlacementOutOfLimits], mod.ManualReviewReasons);
        Assert.Equal(["AssetBundles/painting/beierfasite_2", "AssetBundles/painting/beierfasite_2_tex"], mod.ModDraft.FilePaths);
        Assert.Equal([false, true], mod.Files.Select(proposedFile => proposedFile.IsChangedSinceExport));
        Assert.Equal(["AssetBundles/painting/beierfasite_2_n"], mod.MissingFilePaths);
        Assert.Null(mod.PreviewImagePath);
        Assert.False(mod.ModDraft.HasPreviewImage);
        Assert.Equal(ModPreviewPlacement.MinimumZoom, mod.ModDraft.PreviewPlacement.CardZoom);
        Assert.Empty(plan.Issues);
    }

    // As in any other layout, a file goes to the game path its bundle names, also from a directory the game does not have.
    [Fact]
    public async Task AListedFileOutsideTheGamesDirectoriesGoesWhereItsBundleSays()
    {
        using DirectoryTreeBuilder tree = new DirectoryTreeBuilder()
            .Bundle($"{BelfastDirectory}/Painting/beierfasite_2")
            .Bundle($"{BelfastDirectory}/unknown/beierfasite_2_tex", "painting/beierfasite_2_tex")
            .Image($"{BelfastDirectory}/preview.png");
        await WriteAsync(tree, BelfastDirectory, CreateFile(tree, BelfastDirectory, "Painting/beierfasite_2", "unknown/beierfasite_2_tex"));

        ImportPlan plan = new ImportPlanner().Plan(tree.RootPath, TestShipsAndCharacters.Index, null, TestContext.Current.CancellationToken);

        ImportPlanAssert.AssertEveryFileAccountedForOnce(tree, plan);
        ProposedMod mod = Assert.Single(plan.Mods);
        Assert.Equal(["AssetBundles/painting/beierfasite_2", "AssetBundles/painting/beierfasite_2_tex"], mod.Files.Select(file => file.TargetPath));
        Assert.Equal(["AssetBundles/painting/beierfasite_2", "AssetBundles/painting/beierfasite_2_tex"], mod.ModDraft.FilePaths);
        Assert.Empty(mod.ManualReviewReasons);
        Assert.DoesNotContain(mod.Files, file => file.IsNamedOtherwise);
    }

    [Fact]
    public async Task AModThatChangedSinceTheExportIsUploadedOnlyOnceChecked()
    {
        using DirectoryTreeBuilder tree = new DirectoryTreeBuilder()
            .Bundle($"{BelfastDirectory}/painting/beierfasite_2");
        await WriteAsync(tree, BelfastDirectory, CreateFile(tree, BelfastDirectory, "painting/beierfasite_2"));
        ImportReviewValidator validator = new ImportReviewValidator(new ModMetadataValidator());

        ReviewedMod mod = new ReviewedMod(Assert.Single(new ImportPlanner().Plan(tree.RootPath, TestShipsAndCharacters.Index, null, TestContext.Current.CancellationToken).Mods));
        ModReviewState stateBefore = validator.GetState(mod, validator.Validate([mod], []).Single());
        mod.IsChecked = true;
        ModReviewState stateAfter = validator.GetState(mod, validator.Validate([mod], []).Single());

        Assert.True(mod.NeedsCheck);
        Assert.Equal([ManualReviewReason.PreviewMissing], mod.CheckReasons);
        Assert.Equal(ModReviewState.ToCheck, stateBefore);
        Assert.Equal(ModReviewState.Ready, stateAfter);
    }

    // Nothing is taken from a metadata file that cannot be read or lists the files wrongly, and the importer does not look for a mod in the directory another way.
    [Fact]
    public async Task ABrokenMetadataFileMakesItsDirectoryAnInvalidMod()
    {
        using DirectoryTreeBuilder tree = new DirectoryTreeBuilder()
            .Bundle("Unreadable/painting/beierfasite_2")
            .Bundle("Later version/painting/beierfasite_2")
            .Bundle("No files/painting/beierfasite_2")
            .Bundle("Listed twice/painting/beierfasite_2")
            .Bundle("All missing/painting/beierfasite_2");
        File.WriteAllText(tree.GetFullPath($"Unreadable/{ModMetadataFile.FileName}"), "not json");
        File.WriteAllText(tree.GetFullPath($"Later version/{ModMetadataFile.FileName}"), "{ \"formatVersion\": 2 }");
        ModMetadataFile noFiles = CreateFile(tree, "No files");
        await WriteAsync(tree, "No files", noFiles);
        ModMetadataFile listedTwice = CreateFile(tree, "Listed twice", "painting/beierfasite_2", "painting/beierfasite_2");
        await WriteAsync(tree, "Listed twice", listedTwice);
        ModMetadataFile allMissing = CreateFile(tree, "All missing", "painting/beierfasite_2");
        allMissing.Files[0].TargetPath = "AssetBundles/painting/gone";
        await WriteAsync(tree, "All missing", allMissing);

        ImportPlan plan = new ImportPlanner().Plan(tree.RootPath, TestShipsAndCharacters.Index, null, TestContext.Current.CancellationToken);

        ImportPlanAssert.Matches(tree, plan, [],
        [
            new ExpectedIssue("All missing", ImportIssueKind.Invalid, ImportIssueReason.MetadataFileFilesMissing),
            new ExpectedIssue("Later version", ImportIssueKind.Invalid, ImportIssueReason.MetadataFileVersionUnknown),
            new ExpectedIssue("Listed twice", ImportIssueKind.Invalid, ImportIssueReason.MetadataFileInvalid, "AssetBundles/painting/beierfasite_2"),
            new ExpectedIssue("No files", ImportIssueKind.Invalid, ImportIssueReason.MetadataFileInvalid),
            new ExpectedIssue("Unreadable", ImportIssueKind.Invalid, ImportIssueReason.MetadataFileUnreadable)
        ]);
    }

    // A metadata file whose game files are the listed files, at their places under modDirectory, as they are now.
    private static ModMetadataFile CreateFile(DirectoryTreeBuilder tree, string modDirectory, params string[] relativePaths) =>
        CreateFile(tree, modDirectory, relativePaths, BelfastName, "preview.png");

    // A mod without a preview, with one game file.
    private static ModMetadataFile CreateFileWithoutPreview(DirectoryTreeBuilder tree, string modDirectory, string relativePath, string name) =>
        CreateFile(tree, modDirectory, [relativePath], name, null);

    private static ModMetadataFile CreateFile(DirectoryTreeBuilder tree, string modDirectory, IReadOnlyList<string> relativePaths, string name, string? preview)
    {
        IEnumerable<ModMetadataFileEntry> entryQuery =
            from relativePath in relativePaths
            select CreateEntry(tree, modDirectory, relativePath);

        List<ModMetadataFileEntry> entries = entryQuery.ToList();

        return new ModMetadataFile
        {
            Name = name,
            Description = "Served tea.",
            Authors = ["Someone"],
            Source = "https://example.org/belfast",
            Category = ModConstants.Categories.Skin,
            SubCategory = ModConstants.SkinSubCategories.Static,
            ShipOrCharacterIds = [TestShips.Belfast],
            Files = entries,
            Preview = preview,
            PreviewPlacement = new ModPreviewPlacement { CardCenterX = 0.25, CardCenterY = 0.75, CardZoom = 1.5, DetailsZoom = 2 }
        };
    }

    private static ModMetadataFileEntry CreateEntry(DirectoryTreeBuilder tree, string modDirectory, string relativePath)
    {
        byte[] content = File.ReadAllBytes(tree.GetFullPath($"{modDirectory}/{relativePath}"));

        return new ModMetadataFileEntry
        {
            TargetPath = $"AssetBundles/{relativePath}",
            ContentHash = Convert.ToHexStringLower(SHA256.HashData(content)),
            ContentLength = content.Length
        };
    }

    // An unused file at its place under the mod's "unused" directory, as it is now.
    private static ModMetadataFileUnusedEntry CreateUnusedEntry(DirectoryTreeBuilder tree, string modDirectory, string path)
    {
        byte[] content = File.ReadAllBytes(tree.GetFullPath($"{modDirectory}/unused/{path}"));

        return new ModMetadataFileUnusedEntry
        {
            Path = path,
            ContentHash = Convert.ToHexStringLower(SHA256.HashData(content)),
            ContentLength = content.Length
        };
    }

    private Task WriteAsync(DirectoryTreeBuilder tree, string modDirectory, ModMetadataFile file) =>
        _writer.WriteAsync(tree.GetFullPath(modDirectory), file, TestContext.Current.CancellationToken);
}
