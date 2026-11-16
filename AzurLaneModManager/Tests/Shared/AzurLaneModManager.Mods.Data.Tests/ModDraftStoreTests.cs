using AzurLaneModManager.Mods.Drafts;
using AzurLaneModManager.Mods.Files;
using AzurLaneModManager.Mods.Install;
using AzurLaneModManager.Tests.Support.Catalogs;

namespace AzurLaneModManager.Mods.Data.Tests;

public sealed class ModDraftStoreTests
{
    private const string FilePath = "AssetBundles/live2d/x";

    [Fact]
    public async Task AddsADraftWithItsAnnouncedFiles()
    {
        await using ModCatalogFixture fixture = new ModCatalogFixture();
        ModDraftStore store = fixture.ModDraftStore;
        CancellationToken cancellationToken = TestContext.Current.CancellationToken;
        Guid draftId = Guid.NewGuid();

        await store.AddDraftAsync(BuildDraft(draftId, "Draft mod", FilePath), cancellationToken);
        ModDraft? storedDraft = await store.GetDraftAsync(draftId, cancellationToken);
        bool exists = await store.DraftNameExistsAsync("Draft mod", cancellationToken);

        Assert.NotNull(storedDraft);
        ModDraftFile storedFile = Assert.Single(storedDraft.Files);
        Assert.Equal(draftId, storedFile.ModId);
        Assert.False(storedFile.IsReceived);
        Assert.True(exists);
    }

    [Fact]
    public async Task DoesNotShowUpAsAModInTheCatalog()
    {
        await using ModCatalogFixture fixture = new ModCatalogFixture();
        ModCatalogStoreSpy catalogStore = fixture.ModCatalogStore;
        CancellationToken cancellationToken = TestContext.Current.CancellationToken;
        Guid draftId = Guid.NewGuid();
        await fixture.ModDraftStore.AddDraftAsync(new ModDraft { Id = draftId, Name = "Draft mod" }, cancellationToken);

        IReadOnlyList<Mod> mods = await catalogStore.GetModsAsync(cancellationToken);
        int modCount = await catalogStore.CountModsAsync(cancellationToken);
        Mod? mod = await catalogStore.GetModAsync(draftId, cancellationToken);

        Assert.Empty(mods);
        Assert.Equal(0, modCount);
        Assert.Null(mod);
    }

    [Fact]
    public async Task SavesAnAnnouncedFileAndMovesLastActivityForward()
    {
        await using ModCatalogFixture fixture = new ModCatalogFixture();
        ModDraftStore store = fixture.ModDraftStore;
        CancellationToken cancellationToken = TestContext.Current.CancellationToken;
        Guid draftId = Guid.NewGuid();
        ModDraft draft = BuildDraft(draftId, "Draft mod", FilePath);
        draft.LastActivityUtc = new DateTime(2020, 1, 1, 0, 0, 0, DateTimeKind.Utc);
        await store.AddDraftAsync(draft, cancellationToken);

        ModDraftFile? savedFile = await store.SaveDraftFileAsync(draftId, FilePath, "hash1", 10, cancellationToken);
        ModDraft? draftAfterFirstSave = await store.GetDraftAsync(draftId, cancellationToken);

        Assert.NotNull(savedFile);
        Assert.Equal("hash1", savedFile.ContentHash);
        Assert.Equal(10, savedFile.ContentLength);
        Assert.NotNull(draftAfterFirstSave);
        Assert.True(draftAfterFirstSave.LastActivityUtc > draft.LastActivityUtc);

        ModDraftFile? resavedFile = await store.SaveDraftFileAsync(draftId, FilePath, "hash2", 20, cancellationToken);

        Assert.NotNull(resavedFile);
        Assert.Equal("hash2", resavedFile.ContentHash);
        Assert.Equal(20, resavedFile.ContentLength);

        ModDraftFile? unannouncedResult =
            await store.SaveDraftFileAsync(draftId, "AssetBundles/live2d/unannounced", "hash3", 30, cancellationToken);
        ModDraft? draftAfterUnannouncedSave = await store.GetDraftAsync(draftId, cancellationToken);

        Assert.Null(unannouncedResult);
        Assert.NotNull(draftAfterUnannouncedSave);
        Assert.Single(draftAfterUnannouncedSave.Files);
    }

    [Fact]
    public async Task OrdersDraftsByMostRecentActivityFirst()
    {
        await using ModCatalogFixture fixture = new ModCatalogFixture();
        ModDraftStore store = fixture.ModDraftStore;
        CancellationToken cancellationToken = TestContext.Current.CancellationToken;
        Guid olderDraftId = Guid.NewGuid();
        Guid newerDraftId = Guid.NewGuid();
        await store.AddDraftAsync(BuildDraft(olderDraftId, "Older draft", "AssetBundles/live2d/x"), cancellationToken);
        await store.AddDraftAsync(BuildDraft(newerDraftId, "Newer draft", "AssetBundles/live2d/y"), cancellationToken);

        // Saving a file to the older draft first and the newer draft last makes their LastActivityUtc order explicit, without depending on real time passing between them.
        await store.SaveDraftFileAsync(olderDraftId, "AssetBundles/live2d/x", "hash", 1, cancellationToken);
        await store.SaveDraftFileAsync(newerDraftId, "AssetBundles/live2d/y", "hash", 1, cancellationToken);

        IReadOnlyList<ModDraft> drafts = await store.GetDraftsAsync(cancellationToken);

        Assert.Equal(new[] { newerDraftId, olderDraftId }, drafts.Select(draft => draft.Id));
    }

    [Fact]
    public async Task MarksThePreviewAsReceived()
    {
        await using ModCatalogFixture fixture = new ModCatalogFixture();
        ModDraftStore store = fixture.ModDraftStore;
        CancellationToken cancellationToken = TestContext.Current.CancellationToken;
        Guid draftId = Guid.NewGuid();
        await store.AddDraftAsync(new ModDraft { Id = draftId, Name = "Draft mod", ExpectsPreview = true }, cancellationToken);

        await store.MarkDraftPreviewReceivedAsync(draftId, cancellationToken);
        ModDraft? draft = await store.GetDraftAsync(draftId, cancellationToken);

        Assert.NotNull(draft);
        Assert.True(draft.PreviewReceived);
    }

    [Fact]
    public async Task RemovesADraftWithItsFiles()
    {
        await using ModCatalogFixture fixture = new ModCatalogFixture();
        ModDraftStore store = fixture.ModDraftStore;
        CancellationToken cancellationToken = TestContext.Current.CancellationToken;
        Guid draftId = Guid.NewGuid();
        await store.AddDraftAsync(BuildDraft(draftId, "Draft mod", FilePath), cancellationToken);

        await store.RemoveDraftAsync(draftId, cancellationToken);

        Assert.Null(await store.GetDraftAsync(draftId, cancellationToken));
    }

    [Fact]
    public async Task RemovingAnUnknownDraftDoesNothing()
    {
        await using ModCatalogFixture fixture = new ModCatalogFixture();
        CancellationToken cancellationToken = TestContext.Current.CancellationToken;

        Exception? caught = await Record.ExceptionAsync(RemoveUnknownDraftAsync);

        Assert.Null(caught);

        Task RemoveUnknownDraftAsync() =>
            fixture.ModDraftStore.RemoveDraftAsync(Guid.NewGuid(), cancellationToken);
    }

    [Fact]
    public async Task CommitTurnsADraftIntoAModAndRemovesTheDraft()
    {
        await using ModCatalogFixture fixture = new ModCatalogFixture();
        ModDraftStore store = fixture.ModDraftStore;
        CancellationToken cancellationToken = TestContext.Current.CancellationToken;
        Guid draftId = Guid.NewGuid();
        await store.AddDraftAsync(BuildDraft(draftId, "Draft mod", FilePath), cancellationToken);
        Guid fileId = Guid.NewGuid();
        Mod committedMod = new Mod
        {
            Id = draftId,
            Name = "Committed mod",
            Files = [new ModFile { Id = fileId, TargetPath = FilePath, ContentHash = "abc", ContentLength = 1 }]
        };

        await store.CommitDraftAsync(committedMod, cancellationToken);

        Assert.Null(await store.GetDraftAsync(draftId, cancellationToken));

        Mod? storedMod = await fixture.ModCatalogStore.GetModAsync(draftId, cancellationToken);
        Assert.NotNull(storedMod);
        Assert.Equal("Committed mod", storedMod.Name);
        ModFile storedFile = Assert.Single(storedMod.Files);
        Assert.Equal(fileId, storedFile.Id);
        Assert.Equal(ModInstallStatus.NotInstalled, storedMod.InstallState!.Status);
    }

    [Fact]
    public async Task AddsADraftWithItsAnnouncedUnusedFilesAndSavesThem()
    {
        await using ModCatalogFixture fixture = new ModCatalogFixture();
        ModDraftStore store = fixture.ModDraftStore;
        CancellationToken cancellationToken = TestContext.Current.CancellationToken;
        Guid draftId = Guid.NewGuid();
        ModDraft draft = BuildDraft(draftId, "Draft mod", FilePath);
        draft.UnusedFiles = [new ModDraftUnusedFile { Id = Guid.NewGuid(), Path = "readme.txt" }];
        await store.AddDraftAsync(draft, cancellationToken);

        ModDraft? storedDraft = await store.GetDraftAsync(draftId, cancellationToken);
        ModDraftUnusedFile? savedFile = await store.SaveDraftUnusedFileAsync(draftId, "readme.txt", "hash", 4, cancellationToken);
        ModDraftUnusedFile? unannouncedFile = await store.SaveDraftUnusedFileAsync(draftId, "other.txt", "hash", 4, cancellationToken);
        ModDraft? draftAfterSave = await store.GetDraftAsync(draftId, cancellationToken);

        Assert.NotNull(storedDraft);
        ModDraftUnusedFile storedFile = Assert.Single(storedDraft.UnusedFiles);
        Assert.Equal(draftId, storedFile.ModId);
        Assert.False(storedFile.IsReceived);
        Assert.NotNull(savedFile);
        Assert.Equal("hash", savedFile.ContentHash);
        Assert.Equal(4, savedFile.ContentLength);
        Assert.Null(unannouncedFile);
        Assert.NotNull(draftAfterSave);
        Assert.True(Assert.Single(draftAfterSave.UnusedFiles).IsReceived);
    }

    [Fact]
    public async Task AChangeKeepsTheUnusedFilesStillAnnouncedAndDropsTheOthers()
    {
        await using ModCatalogFixture fixture = new ModCatalogFixture();
        ModDraftStore store = fixture.ModDraftStore;
        CancellationToken cancellationToken = TestContext.Current.CancellationToken;
        Guid draftId = Guid.NewGuid();
        ModDraft draft = BuildDraft(draftId, "Draft mod", FilePath);
        draft.UnusedFiles =
        [
            new ModDraftUnusedFile { Id = Guid.NewGuid(), Path = "kept.txt" },
            new ModDraftUnusedFile { Id = Guid.NewGuid(), Path = "dropped.txt" }
        ];
        await store.AddDraftAsync(draft, cancellationToken);
        await store.SaveDraftUnusedFileAsync(draftId, "kept.txt", "hash", 4, cancellationToken);
        ModDraft changedDraft = BuildDraft(draftId, "Draft mod", FilePath);
        changedDraft.UnusedFiles =
        [
            new ModDraftUnusedFile { Path = "KEPT.txt" },
            new ModDraftUnusedFile { Path = "added.png" }
        ];

        bool changed = await store.ChangeDraftAsync(changedDraft, cancellationToken);
        ModDraft? storedDraft = await store.GetDraftAsync(draftId, cancellationToken);

        Assert.True(changed);
        Assert.NotNull(storedDraft);
        Assert.Equal(new[] { "added.png", "kept.txt" }, storedDraft.UnusedFiles.Select(file => file.Path).Order(StringComparer.Ordinal));
        Assert.True(Assert.Single(storedDraft.UnusedFiles, file => file.Path == "kept.txt").IsReceived);
        Assert.False(Assert.Single(storedDraft.UnusedFiles, file => file.Path == "added.png").IsReceived);
    }

    [Fact]
    public async Task CommitKeepsTheModsUnusedFiles()
    {
        await using ModCatalogFixture fixture = new ModCatalogFixture();
        ModDraftStore store = fixture.ModDraftStore;
        CancellationToken cancellationToken = TestContext.Current.CancellationToken;
        Guid draftId = Guid.NewGuid();
        await store.AddDraftAsync(BuildDraft(draftId, "Draft mod", FilePath), cancellationToken);
        Mod committedMod = new Mod
        {
            Id = draftId,
            Name = "Committed mod",
            Files = [new ModFile { Id = Guid.NewGuid(), TargetPath = FilePath, ContentHash = "abc", ContentLength = 1 }],
            UnusedFiles = [new ModUnusedFile { Id = Guid.NewGuid(), Path = "readme.txt", ContentHash = "def", ContentLength = 2 }]
        };

        await store.CommitDraftAsync(committedMod, cancellationToken);
        Mod? storedMod = await fixture.ModCatalogStore.GetModAsync(draftId, cancellationToken);

        Assert.NotNull(storedMod);
        Assert.Equal(draftId, Assert.Single(storedMod.UnusedFiles).ModId);
    }

    private static ModDraft BuildDraft(Guid draftId, string name, string filePath) =>
        new ModDraft
        {
            Id = draftId,
            Name = name,
            Files = [new ModDraftFile { Id = Guid.NewGuid(), TargetPath = filePath }]
        };
}
