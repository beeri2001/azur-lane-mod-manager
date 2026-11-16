using AzurLaneModManager.Mods.Files;
using AzurLaneModManager.Mods.Install;
using AzurLaneModManager.Tests.Support.Catalogs;
using Microsoft.EntityFrameworkCore;

namespace AzurLaneModManager.Mods.Data.Tests;

public sealed class ModCatalogStoreTests
{
    [Fact]
    public async Task AddsAModWithItsFilesAndADefaultInstallState()
    {
        await using ModCatalogFixture fixture = new ModCatalogFixture();
        ModCatalogStoreSpy store = fixture.ModCatalogStore;
        CancellationToken cancellationToken = TestContext.Current.CancellationToken;
        Guid modId = Guid.NewGuid();
        Mod newMod = new Mod
        {
            Id = modId,
            Name = "Test mod",
            Files = [BuildFile(Guid.NewGuid(), "AssetBundles/live2d/x")]
        };

        await store.AddModAsync(newMod, cancellationToken);
        Mod? storedMod = await store.GetModAsync(modId, cancellationToken);

        Assert.NotNull(storedMod);
        ModFile storedFile = Assert.Single(storedMod.Files);
        Assert.Equal(modId, storedFile.ModId);
        Assert.NotNull(storedMod.InstallState);
        Assert.Equal(ModInstallStatus.NotInstalled, storedMod.InstallState.Status);
    }

    [Fact]
    public async Task GetsAllModsOrderedByNameWithTheirFilesAndInstallState()
    {
        await using ModCatalogFixture fixture = new ModCatalogFixture();
        ModCatalogStoreSpy store = fixture.ModCatalogStore;
        CancellationToken cancellationToken = TestContext.Current.CancellationToken;
        await store.AddModAsync(BuildMod("Zebra mod"), cancellationToken);
        await store.AddModAsync(BuildMod("Amagi mod"), cancellationToken);

        IReadOnlyList<Mod> mods = await store.GetModsAsync(cancellationToken);
        int modCount = await store.CountModsAsync(cancellationToken);

        Assert.Equal(2, modCount);
        Assert.Equal(new[] { "Amagi mod", "Zebra mod" }, mods.Select(mod => mod.Name));
        Assert.All(mods, mod => Assert.NotNull(mod.InstallState));
        Assert.All(mods, mod => Assert.Single(mod.Files));
    }

    [Fact]
    public async Task OrdersModsByNameIgnoringLetterCase()
    {
        await using ModCatalogFixture fixture = new ModCatalogFixture();
        ModCatalogStoreSpy store = fixture.ModCatalogStore;
        CancellationToken cancellationToken = TestContext.Current.CancellationToken;
        await store.AddModAsync(BuildMod("zebra mod"), cancellationToken);
        await store.AddModAsync(BuildMod("Belfast mod"), cancellationToken);
        await store.AddModAsync(BuildMod("amagi mod"), cancellationToken);

        IReadOnlyList<Mod> mods = await store.GetModsAsync(cancellationToken);

        Assert.Equal(new[] { "amagi mod", "Belfast mod", "zebra mod" }, mods.Select(mod => mod.Name));
    }

    [Fact]
    public async Task UpsertAddsAModWithANewId()
    {
        await using ModCatalogFixture fixture = new ModCatalogFixture();
        ModCatalogStoreSpy store = fixture.ModCatalogStore;
        CancellationToken cancellationToken = TestContext.Current.CancellationToken;
        Mod newMod = BuildMod("New mod");

        await store.UpsertModAsync(newMod, cancellationToken);

        Mod? storedMod = await store.GetModAsync(newMod.Id, cancellationToken);
        Assert.NotNull(storedMod);
        Assert.Equal("New mod", storedMod.Name);
    }

    [Fact]
    public async Task UpsertUpdatesAnExistingModsMetadataAndFilesButLeavesInstallStateAlone()
    {
        await using ModCatalogFixture fixture = new ModCatalogFixture();
        ModCatalogStoreSpy store = fixture.ModCatalogStore;
        CancellationToken cancellationToken = TestContext.Current.CancellationToken;
        Guid modId = Guid.NewGuid();
        Guid keptFileId = Guid.NewGuid();
        Guid removedFileId = Guid.NewGuid();
        Guid addedFileId = Guid.NewGuid();
        Mod originalMod = new Mod
        {
            Id = modId,
            Name = "Original name",
            Description = "Original description",
            Authors = ["old"],
            Files =
            [
                BuildFile(keptFileId, "AssetBundles/live2d/kept", "old-hash", 1),
                BuildFile(removedFileId, "AssetBundles/live2d/removed")
            ]
        };
        await store.AddModAsync(originalMod, cancellationToken);
        await store.SetInstallStateAsync(modId, ModInstallStatus.Installed, cancellationToken);
        Mod updatedMod = new Mod
        {
            Id = modId,
            Name = "Updated name",
            Description = "Updated description",
            Authors = ["new"],
            Files =
            [
                BuildFile(keptFileId, "AssetBundles/live2d/kept", "new-hash", 2),
                BuildFile(addedFileId, "AssetBundles/live2d/added")
            ]
        };

        await store.UpsertModAsync(updatedMod, cancellationToken);
        Mod? storedMod = await store.GetModAsync(modId, cancellationToken);

        Assert.NotNull(storedMod);
        Assert.Equal("Updated name", storedMod.Name);
        Assert.Equal("Updated description", storedMod.Description);
        Assert.Equal(new[] { "new" }, storedMod.Authors);
        Assert.Equal(2, storedMod.Files.Count);
        Assert.DoesNotContain(storedMod.Files, file => file.Id == removedFileId);
        ModFile keptFile = Assert.Single(storedMod.Files, file => file.Id == keptFileId);
        Assert.Equal("new-hash", keptFile.ContentHash);
        Assert.Equal(2, keptFile.ContentLength);
        Assert.Contains(storedMod.Files, file => file.Id == addedFileId);
        Assert.Equal(ModInstallStatus.Installed, storedMod.InstallState!.Status);
    }

    [Fact]
    public async Task RemovesAModWithItsFilesAndInstallState()
    {
        await using ModCatalogFixture fixture = new ModCatalogFixture();
        ModCatalogStoreSpy store = fixture.ModCatalogStore;
        CancellationToken cancellationToken = TestContext.Current.CancellationToken;
        Guid modId = Guid.NewGuid();
        Guid fileId = Guid.NewGuid();
        Mod mod = new Mod
        {
            Id = modId,
            Name = "Removable mod",
            Files = [BuildFile(fileId, "AssetBundles/live2d/x")]
        };
        await store.AddModAsync(mod, cancellationToken);

        await store.RemoveModAsync(modId, cancellationToken);

        Assert.Null(await store.GetModAsync(modId, cancellationToken));
        Assert.Null(await store.FindFileAsync(modId, fileId, cancellationToken));
    }

    [Fact]
    public async Task RemovingAnUnknownModDoesNothing()
    {
        await using ModCatalogFixture fixture = new ModCatalogFixture();
        CancellationToken cancellationToken = TestContext.Current.CancellationToken;

        Exception? caught = await Record.ExceptionAsync(RemoveUnknownModAsync);

        Assert.Null(caught);

        Task RemoveUnknownModAsync() =>
            fixture.ModCatalogStore.RemoveModAsync(Guid.NewGuid(), cancellationToken);
    }

    [Fact]
    public async Task SetsTheInstallStateOfAnExistingMod()
    {
        await using ModCatalogFixture fixture = new ModCatalogFixture();
        ModCatalogStoreSpy store = fixture.ModCatalogStore;
        CancellationToken cancellationToken = TestContext.Current.CancellationToken;
        Mod mod = BuildMod("Mod with state");
        await store.AddModAsync(mod, cancellationToken);

        await store.SetInstallStateAsync(mod.Id, ModInstallStatus.Installed, cancellationToken);
        Mod? storedMod = await store.GetModAsync(mod.Id, cancellationToken);

        Assert.NotNull(storedMod);
        Assert.Equal(ModInstallStatus.Installed, storedMod.InstallState!.Status);
    }

    [Fact]
    public async Task SettingTheInstallStateOfAnUnknownModThrows()
    {
        await using ModCatalogFixture fixture = new ModCatalogFixture();
        CancellationToken cancellationToken = TestContext.Current.CancellationToken;

        await Assert.ThrowsAsync<DbUpdateException>(SetStateOfUnknownModAsync);

        Task SetStateOfUnknownModAsync() =>
            fixture.ModCatalogStore.SetInstallStateAsync(Guid.NewGuid(), ModInstallStatus.Installed, cancellationToken);
    }

    [Fact]
    public async Task FindsAFileByModIdAndFileId()
    {
        await using ModCatalogFixture fixture = new ModCatalogFixture();
        ModCatalogStoreSpy store = fixture.ModCatalogStore;
        CancellationToken cancellationToken = TestContext.Current.CancellationToken;
        Guid modId = Guid.NewGuid();
        Guid fileId = Guid.NewGuid();
        Mod mod = new Mod
        {
            Id = modId,
            Name = "Mod with a file",
            Files = [BuildFile(fileId, "AssetBundles/live2d/x")]
        };
        await store.AddModAsync(mod, cancellationToken);
        Mod otherMod = BuildMod("Other mod");
        await store.AddModAsync(otherMod, cancellationToken);

        ModFile? foundFile = await store.FindFileAsync(modId, fileId, cancellationToken);
        ModFile? notFoundFile = await store.FindFileAsync(otherMod.Id, fileId, cancellationToken);

        Assert.NotNull(foundFile);
        Assert.Equal(fileId, foundFile.Id);
        Assert.Null(notFoundFile);
    }

    [Fact]
    public async Task FindsAModByItsExactName()
    {
        await using ModCatalogFixture fixture = new ModCatalogFixture();
        ModCatalogStoreSpy store = fixture.ModCatalogStore;
        CancellationToken cancellationToken = TestContext.Current.CancellationToken;
        Mod mod = BuildMod("Exact Name");
        await store.AddModAsync(mod, cancellationToken);

        Mod? foundMod = await store.FindModByNameAsync("Exact Name", cancellationToken);
        bool exists = await store.ModNameExistsAsync("Exact Name", cancellationToken);

        Assert.NotNull(foundMod);
        Assert.Equal(mod.Id, foundMod.Id);
        Assert.True(exists);
    }

    [Fact]
    public async Task DoesNotMatchAnotherLetterCaseOfTheName()
    {
        await using ModCatalogFixture fixture = new ModCatalogFixture();
        ModCatalogStoreSpy store = fixture.ModCatalogStore;
        CancellationToken cancellationToken = TestContext.Current.CancellationToken;
        await store.AddModAsync(BuildMod("Exact Name"), cancellationToken);

        Mod? foundMod = await store.FindModByNameAsync("EXACT NAME", cancellationToken);
        bool exists = await store.ModNameExistsAsync("EXACT NAME", cancellationToken);

        Assert.Null(foundMod);
        Assert.False(exists);
    }

    [Fact]
    public async Task AddsAModWithItsUnusedFiles()
    {
        await using ModCatalogFixture fixture = new ModCatalogFixture();
        ModCatalogStoreSpy store = fixture.ModCatalogStore;
        CancellationToken cancellationToken = TestContext.Current.CancellationToken;
        Mod newMod = BuildMod("Mod with notes");
        newMod.UnusedFiles = [BuildUnusedFile(Guid.NewGuid(), "notes/readme.txt")];

        await store.AddModAsync(newMod, cancellationToken);
        Mod? storedMod = await store.GetModAsync(newMod.Id, cancellationToken);
        IReadOnlyList<Mod> mods = await store.GetModsAsync(cancellationToken);

        Assert.NotNull(storedMod);
        ModUnusedFile storedFile = Assert.Single(storedMod.UnusedFiles);
        Assert.Equal(newMod.Id, storedFile.ModId);
        Assert.Equal("notes/readme.txt", storedFile.Path);
        Assert.Equal("def", storedFile.ContentHash);
        Assert.Equal(5, storedFile.ContentLength);
        Assert.Single(Assert.Single(mods).UnusedFiles);
    }

    [Fact]
    public async Task UpsertUpdatesAnExistingModsUnusedFiles()
    {
        await using ModCatalogFixture fixture = new ModCatalogFixture();
        ModCatalogStoreSpy store = fixture.ModCatalogStore;
        CancellationToken cancellationToken = TestContext.Current.CancellationToken;
        Guid keptFileId = Guid.NewGuid();
        Guid removedFileId = Guid.NewGuid();
        Guid addedFileId = Guid.NewGuid();
        Mod originalMod = BuildMod("Mod with notes");
        originalMod.UnusedFiles = [BuildUnusedFile(keptFileId, "kept.txt"), BuildUnusedFile(removedFileId, "removed.txt")];
        await store.AddModAsync(originalMod, cancellationToken);
        Mod updatedMod = BuildMod("Mod with notes");
        updatedMod.Id = originalMod.Id;
        updatedMod.UnusedFiles = [BuildUnusedFile(keptFileId, "kept.txt", "new-hash", 7), BuildUnusedFile(addedFileId, "added.png")];

        await store.UpsertModAsync(updatedMod, cancellationToken);
        Mod? storedMod = await store.GetModAsync(originalMod.Id, cancellationToken);

        Assert.NotNull(storedMod);
        Assert.Equal(2, storedMod.UnusedFiles.Count);
        Assert.DoesNotContain(storedMod.UnusedFiles, file => file.Id == removedFileId);
        ModUnusedFile keptFile = Assert.Single(storedMod.UnusedFiles, file => file.Id == keptFileId);
        Assert.Equal("new-hash", keptFile.ContentHash);
        Assert.Equal(7, keptFile.ContentLength);
        Assert.Contains(storedMod.UnusedFiles, file => file.Id == addedFileId);
    }

    [Fact]
    public async Task FindsAnUnusedFileByModIdAndFileIdUntilTheModIsRemoved()
    {
        await using ModCatalogFixture fixture = new ModCatalogFixture();
        ModCatalogStoreSpy store = fixture.ModCatalogStore;
        CancellationToken cancellationToken = TestContext.Current.CancellationToken;
        Guid fileId = Guid.NewGuid();
        Mod mod = BuildMod("Mod with notes");
        mod.UnusedFiles = [BuildUnusedFile(fileId, "readme.txt")];
        await store.AddModAsync(mod, cancellationToken);
        Mod otherMod = BuildMod("Other mod");
        await store.AddModAsync(otherMod, cancellationToken);

        ModUnusedFile? foundFile = await store.FindUnusedFileAsync(mod.Id, fileId, cancellationToken);
        ModUnusedFile? notFoundFile = await store.FindUnusedFileAsync(otherMod.Id, fileId, cancellationToken);
        await store.RemoveModAsync(mod.Id, cancellationToken);
        ModUnusedFile? removedFile = await store.FindUnusedFileAsync(mod.Id, fileId, cancellationToken);

        Assert.NotNull(foundFile);
        Assert.Equal("readme.txt", foundFile.Path);
        Assert.Null(notFoundFile);
        Assert.Null(removedFile);
    }

    private static Mod BuildMod(string name) =>
        new Mod
        {
            Id = Guid.NewGuid(),
            Name = name,
            Files = [BuildFile(Guid.NewGuid(), "AssetBundles/live2d/x")]
        };

    private static ModFile BuildFile(Guid id, string targetPath, string contentHash = "abc", long contentLength = 10) =>
        new ModFile { Id = id, TargetPath = targetPath, ContentHash = contentHash, ContentLength = contentLength };

    private static ModUnusedFile BuildUnusedFile(Guid id, string path, string contentHash = "def", long contentLength = 5) =>
        new ModUnusedFile { Id = id, Path = path, ContentHash = contentHash, ContentLength = contentLength };
}
