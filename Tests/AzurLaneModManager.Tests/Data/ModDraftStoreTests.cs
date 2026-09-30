using AzurLaneModManager.Core.Mods;
using AzurLaneModManager.Tests.Support;

namespace AzurLaneModManager.Tests.Data;

public sealed class ModDraftStoreTests
{
    [Fact]
    public async Task AddsADraftWithItsAnnouncedFiles()
    {
        await using ModCatalogFixture fixture = new ModCatalogFixture();
        CancellationToken cancellationToken = TestContext.Current.CancellationToken;
        Guid draftId = Guid.NewGuid();
        ModDraft newDraft = new ModDraft
        {
            Id = draftId,
            Name = "Draft mod",
            Files = [new ModDraftFile { Id = Guid.NewGuid(), TargetPath = "AssetBundles/live2d/x" }]
        };

        await fixture.ModDraftStore.AddDraftAsync(newDraft, cancellationToken);
        ModDraft? storedDraft = await fixture.ModDraftStore.GetDraftAsync(draftId, cancellationToken);
        bool exists = await fixture.ModDraftStore.DraftNameExistsAsync("Draft mod", cancellationToken);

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
        CancellationToken cancellationToken = TestContext.Current.CancellationToken;
        Guid draftId = Guid.NewGuid();
        await fixture.ModDraftStore.AddDraftAsync(new ModDraft { Id = draftId, Name = "Draft mod" }, cancellationToken);

        IReadOnlyList<Mod> mods = await fixture.ModCatalogStore.GetModsAsync(cancellationToken);
        int modCount = await fixture.ModCatalogStore.CountModsAsync(cancellationToken);
        Mod? mod = await fixture.ModCatalogStore.GetModAsync(draftId, cancellationToken);

        Assert.Empty(mods);
        Assert.Equal(0, modCount);
        Assert.Null(mod);
    }

    [Fact]
    public async Task SavesAnAnnouncedFileAndMovesLastActivityForward()
    {
        await using ModCatalogFixture fixture = new ModCatalogFixture();
        CancellationToken cancellationToken = TestContext.Current.CancellationToken;
        Guid draftId = Guid.NewGuid();
        ModDraft draft = new ModDraft
        {
            Id = draftId,
            Name = "Draft mod",
            LastActivityUtc = new DateTime(2020, 1, 1, 0, 0, 0, DateTimeKind.Utc),
            Files = [new ModDraftFile { Id = Guid.NewGuid(), TargetPath = "AssetBundles/live2d/x" }]
        };
        await fixture.ModDraftStore.AddDraftAsync(draft, cancellationToken);

        ModDraftFile? savedFile = await fixture.ModDraftStore.SaveDraftFileAsync(draftId, "AssetBundles/live2d/x", "hash1", 10, cancellationToken);
        ModDraft? draftAfterFirstSave = await fixture.ModDraftStore.GetDraftAsync(draftId, cancellationToken);

        Assert.NotNull(savedFile);
        Assert.Equal("hash1", savedFile!.ContentHash);
        Assert.Equal(10, savedFile.ContentLength);
        Assert.True(draftAfterFirstSave!.LastActivityUtc > draft.LastActivityUtc);

        ModDraftFile? resavedFile = await fixture.ModDraftStore.SaveDraftFileAsync(draftId, "AssetBundles/live2d/x", "hash2", 20, cancellationToken);

        Assert.Equal("hash2", resavedFile!.ContentHash);
        Assert.Equal(20, resavedFile.ContentLength);

        ModDraftFile? unannouncedResult = await fixture.ModDraftStore.SaveDraftFileAsync(draftId, "AssetBundles/live2d/unannounced", "hash3", 30, cancellationToken);
        ModDraft? draftAfterUnannouncedSave = await fixture.ModDraftStore.GetDraftAsync(draftId, cancellationToken);

        Assert.Null(unannouncedResult);
        Assert.Single(draftAfterUnannouncedSave!.Files);
    }

    [Fact]
    public async Task OrdersDraftsByMostRecentActivityFirst()
    {
        await using ModCatalogFixture fixture = new ModCatalogFixture();
        CancellationToken cancellationToken = TestContext.Current.CancellationToken;
        Guid olderDraftId = Guid.NewGuid();
        Guid newerDraftId = Guid.NewGuid();
        await fixture.ModDraftStore.AddDraftAsync(new ModDraft
        {
            Id = olderDraftId,
            Name = "Older draft",
            Files = [new ModDraftFile { Id = Guid.NewGuid(), TargetPath = "AssetBundles/live2d/x" }]
        }, cancellationToken);
        await fixture.ModDraftStore.AddDraftAsync(new ModDraft
        {
            Id = newerDraftId,
            Name = "Newer draft",
            Files = [new ModDraftFile { Id = Guid.NewGuid(), TargetPath = "AssetBundles/live2d/y" }]
        }, cancellationToken);

        // Saving a file to the older draft first and the newer draft last makes their LastActivityUtc order explicit,
        // without depending on real time passing between them.
        await fixture.ModDraftStore.SaveDraftFileAsync(olderDraftId, "AssetBundles/live2d/x", "hash", 1, cancellationToken);
        await fixture.ModDraftStore.SaveDraftFileAsync(newerDraftId, "AssetBundles/live2d/y", "hash", 1, cancellationToken);

        IReadOnlyList<ModDraft> drafts = await fixture.ModDraftStore.GetDraftsAsync(cancellationToken);

        Assert.Equal(new[] { newerDraftId, olderDraftId }, drafts.Select(draft => draft.Id));
    }

    [Fact]
    public async Task MarksThePreviewAsReceived()
    {
        await using ModCatalogFixture fixture = new ModCatalogFixture();
        CancellationToken cancellationToken = TestContext.Current.CancellationToken;
        Guid draftId = Guid.NewGuid();
        await fixture.ModDraftStore.AddDraftAsync(new ModDraft { Id = draftId, Name = "Draft mod", ExpectsPreview = true }, cancellationToken);

        await fixture.ModDraftStore.MarkDraftPreviewReceivedAsync(draftId, cancellationToken);
        ModDraft? draft = await fixture.ModDraftStore.GetDraftAsync(draftId, cancellationToken);

        Assert.True(draft!.PreviewReceived);
    }

    [Fact]
    public async Task RemovesADraftWithItsFiles()
    {
        await using ModCatalogFixture fixture = new ModCatalogFixture();
        CancellationToken cancellationToken = TestContext.Current.CancellationToken;
        Guid draftId = Guid.NewGuid();
        await fixture.ModDraftStore.AddDraftAsync(new ModDraft
        {
            Id = draftId,
            Name = "Draft mod",
            Files = [new ModDraftFile { Id = Guid.NewGuid(), TargetPath = "AssetBundles/live2d/x" }]
        }, cancellationToken);

        await fixture.ModDraftStore.RemoveDraftAsync(draftId, cancellationToken);

        Assert.Null(await fixture.ModDraftStore.GetDraftAsync(draftId, cancellationToken));
    }

    [Fact]
    public async Task RemovingAnUnknownDraftDoesNothing()
    {
        await using ModCatalogFixture fixture = new ModCatalogFixture();
        CancellationToken cancellationToken = TestContext.Current.CancellationToken;

        Exception? caught = await Record.ExceptionAsync(() => fixture.ModDraftStore.RemoveDraftAsync(Guid.NewGuid(), cancellationToken));

        Assert.Null(caught);
    }

    [Fact]
    public async Task CommitTurnsADraftIntoAModAndRemovesTheDraft()
    {
        await using ModCatalogFixture fixture = new ModCatalogFixture();
        CancellationToken cancellationToken = TestContext.Current.CancellationToken;
        Guid draftId = Guid.NewGuid();
        await fixture.ModDraftStore.AddDraftAsync(new ModDraft
        {
            Id = draftId,
            Name = "Draft mod",
            Files = [new ModDraftFile { Id = Guid.NewGuid(), TargetPath = "AssetBundles/live2d/x" }]
        }, cancellationToken);
        Guid fileId = Guid.NewGuid();
        Mod committedMod = new Mod
        {
            Id = draftId,
            Name = "Committed mod",
            Files = [new ModFile { Id = fileId, TargetPath = "AssetBundles/live2d/x", ContentHash = "abc", ContentLength = 1 }]
        };

        await fixture.ModDraftStore.CommitDraftAsync(committedMod, cancellationToken);

        Assert.Null(await fixture.ModDraftStore.GetDraftAsync(draftId, cancellationToken));

        Mod? storedMod = await fixture.ModCatalogStore.GetModAsync(draftId, cancellationToken);
        Assert.NotNull(storedMod);
        Assert.Equal("Committed mod", storedMod!.Name);
        ModFile storedFile = Assert.Single(storedMod.Files);
        Assert.Equal(fileId, storedFile.Id);
        Assert.Equal(ModInstallStatus.NotInstalled, storedMod.InstallState!.Status);
    }
}
