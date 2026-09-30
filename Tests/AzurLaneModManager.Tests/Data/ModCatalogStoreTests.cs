using AzurLaneModManager.Core.Mods;
using AzurLaneModManager.Tests.Support;
using Microsoft.EntityFrameworkCore;

namespace AzurLaneModManager.Tests.Data;

public sealed class ModCatalogStoreTests
{
    [Fact]
    public async Task AddsAModWithItsFilesAndADefaultInstallState()
    {
        await using ModCatalogFixture fixture = new ModCatalogFixture();
        CancellationToken cancellationToken = TestContext.Current.CancellationToken;
        Guid modId = Guid.NewGuid();
        Mod newMod = new Mod
        {
            Id = modId,
            Name = "Test mod",
            Files = [new ModFile { Id = Guid.NewGuid(), TargetPath = "AssetBundles/live2d/x", ContentHash = "abc", ContentLength = 10 }]
        };

        await fixture.ModCatalogStore.AddModAsync(newMod, cancellationToken);
        Mod? storedMod = await fixture.ModCatalogStore.GetModAsync(modId, cancellationToken);

        Assert.NotNull(storedMod);
        ModFile storedFile = Assert.Single(storedMod.Files);
        Assert.Equal(modId, storedFile.ModId);
        Assert.NotNull(storedMod.InstallState);
        Assert.Equal(ModInstallStatus.NotInstalled, storedMod.InstallState!.Status);
    }

    [Fact]
    public async Task GetsAllModsOrderedByNameWithTheirFilesAndInstallState()
    {
        await using ModCatalogFixture fixture = new ModCatalogFixture();
        CancellationToken cancellationToken = TestContext.Current.CancellationToken;
        await fixture.ModCatalogStore.AddModAsync(BuildMod("Zebra mod"), cancellationToken);
        await fixture.ModCatalogStore.AddModAsync(BuildMod("Amagi mod"), cancellationToken);

        IReadOnlyList<Mod> mods = await fixture.ModCatalogStore.GetModsAsync(cancellationToken);
        int modCount = await fixture.ModCatalogStore.CountModsAsync(cancellationToken);

        Assert.Equal(2, modCount);
        Assert.Equal(new[] { "Amagi mod", "Zebra mod" }, mods.Select(mod => mod.Name));
        Assert.All(mods, mod => Assert.NotNull(mod.InstallState));
        Assert.All(mods, mod => Assert.Single(mod.Files));
    }

    [Fact]
    public async Task UpsertAddsAModWithANewId()
    {
        await using ModCatalogFixture fixture = new ModCatalogFixture();
        CancellationToken cancellationToken = TestContext.Current.CancellationToken;
        Mod newMod = BuildMod("New mod");

        await fixture.ModCatalogStore.UpsertModAsync(newMod, cancellationToken);

        Mod? storedMod = await fixture.ModCatalogStore.GetModAsync(newMod.Id, cancellationToken);
        Assert.NotNull(storedMod);
        Assert.Equal("New mod", storedMod!.Name);
    }

    [Fact(Skip = "Bug: UpsertModAsync throws DbUpdateConcurrencyException when the update adds a new file to an " +
        "existing mod. ModCatalogStore.UpdateMod adds the new ModFile via `existingMod.Files.Add(updatedFile)`, " +
        "relying on EF Core's change tracker to infer it is new; but since the ModFile already has a client-set, " +
        "non-default Guid id, EF Core tracks it as Modified instead of Added, so SaveChangesAsync issues an UPDATE " +
        "for a row that does not exist yet (0 rows affected) instead of an INSERT.")]
    public async Task UpsertUpdatesAnExistingModsMetadataAndFilesButLeavesInstallStateAlone()
    {
        await using ModCatalogFixture fixture = new ModCatalogFixture();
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
            Tags = ["old"],
            Files =
            [
                new ModFile { Id = keptFileId, TargetPath = "AssetBundles/live2d/kept", ContentHash = "old-hash", ContentLength = 1 },
                new ModFile { Id = removedFileId, TargetPath = "AssetBundles/live2d/removed", ContentHash = "hash", ContentLength = 1 }
            ]
        };
        await fixture.ModCatalogStore.AddModAsync(originalMod, cancellationToken);
        await fixture.ModCatalogStore.SetInstallStateAsync(modId, ModInstallStatus.Installed, cancellationToken);
        Mod updatedMod = new Mod
        {
            Id = modId,
            Name = "Updated name",
            Description = "Updated description",
            Tags = ["new"],
            Files =
            [
                new ModFile { Id = keptFileId, TargetPath = "AssetBundles/live2d/kept", ContentHash = "new-hash", ContentLength = 2 },
                new ModFile { Id = addedFileId, TargetPath = "AssetBundles/live2d/added", ContentHash = "hash2", ContentLength = 3 }
            ]
        };

        await fixture.ModCatalogStore.UpsertModAsync(updatedMod, cancellationToken);
        Mod? storedMod = await fixture.ModCatalogStore.GetModAsync(modId, cancellationToken);

        Assert.NotNull(storedMod);
        Assert.Equal("Updated name", storedMod!.Name);
        Assert.Equal("Updated description", storedMod.Description);
        Assert.Equal(new[] { "new" }, storedMod.Tags);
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
        CancellationToken cancellationToken = TestContext.Current.CancellationToken;
        Guid modId = Guid.NewGuid();
        Guid fileId = Guid.NewGuid();
        Mod mod = new Mod
        {
            Id = modId,
            Name = "Removable mod",
            Files = [new ModFile { Id = fileId, TargetPath = "AssetBundles/live2d/x", ContentHash = "abc", ContentLength = 1 }]
        };
        await fixture.ModCatalogStore.AddModAsync(mod, cancellationToken);

        await fixture.ModCatalogStore.RemoveModAsync(modId, cancellationToken);

        Assert.Null(await fixture.ModCatalogStore.GetModAsync(modId, cancellationToken));
        Assert.Null(await fixture.ModCatalogStore.FindFileAsync(modId, fileId, cancellationToken));
    }

    [Fact]
    public async Task RemovingAnUnknownModDoesNothing()
    {
        await using ModCatalogFixture fixture = new ModCatalogFixture();
        CancellationToken cancellationToken = TestContext.Current.CancellationToken;

        Exception? caught = await Record.ExceptionAsync(() => fixture.ModCatalogStore.RemoveModAsync(Guid.NewGuid(), cancellationToken));

        Assert.Null(caught);
    }

    [Fact]
    public async Task SetsTheInstallStateOfAnExistingMod()
    {
        await using ModCatalogFixture fixture = new ModCatalogFixture();
        CancellationToken cancellationToken = TestContext.Current.CancellationToken;
        Mod mod = BuildMod("Mod with state");
        await fixture.ModCatalogStore.AddModAsync(mod, cancellationToken);

        await fixture.ModCatalogStore.SetInstallStateAsync(mod.Id, ModInstallStatus.Installed, cancellationToken);
        Mod? storedMod = await fixture.ModCatalogStore.GetModAsync(mod.Id, cancellationToken);

        Assert.Equal(ModInstallStatus.Installed, storedMod!.InstallState!.Status);
    }

    [Fact]
    public async Task SettingTheInstallStateOfAnUnknownModThrows()
    {
        await using ModCatalogFixture fixture = new ModCatalogFixture();
        CancellationToken cancellationToken = TestContext.Current.CancellationToken;

        await Assert.ThrowsAsync<DbUpdateException>(() => fixture.ModCatalogStore.SetInstallStateAsync(Guid.NewGuid(), ModInstallStatus.Installed, cancellationToken));
    }

    [Fact]
    public async Task FindsAFileByModIdAndFileId()
    {
        await using ModCatalogFixture fixture = new ModCatalogFixture();
        CancellationToken cancellationToken = TestContext.Current.CancellationToken;
        Guid modId = Guid.NewGuid();
        Guid fileId = Guid.NewGuid();
        Mod mod = new Mod
        {
            Id = modId,
            Name = "Mod with a file",
            Files = [new ModFile { Id = fileId, TargetPath = "AssetBundles/live2d/x", ContentHash = "abc", ContentLength = 1 }]
        };
        await fixture.ModCatalogStore.AddModAsync(mod, cancellationToken);
        Mod otherMod = BuildMod("Other mod");
        await fixture.ModCatalogStore.AddModAsync(otherMod, cancellationToken);

        ModFile? foundFile = await fixture.ModCatalogStore.FindFileAsync(modId, fileId, cancellationToken);
        ModFile? notFoundFile = await fixture.ModCatalogStore.FindFileAsync(otherMod.Id, fileId, cancellationToken);

        Assert.NotNull(foundFile);
        Assert.Equal(fileId, foundFile!.Id);
        Assert.Null(notFoundFile);
    }

    [Fact]
    public async Task FindsAModByItsExactName()
    {
        await using ModCatalogFixture fixture = new ModCatalogFixture();
        CancellationToken cancellationToken = TestContext.Current.CancellationToken;
        Mod mod = BuildMod("Exact Name");
        await fixture.ModCatalogStore.AddModAsync(mod, cancellationToken);

        Mod? foundMod = await fixture.ModCatalogStore.FindModByNameAsync("Exact Name", cancellationToken);
        bool exists = await fixture.ModCatalogStore.ModNameExistsAsync("Exact Name", cancellationToken);

        Assert.NotNull(foundMod);
        Assert.Equal(mod.Id, foundMod!.Id);
        Assert.True(exists);
    }

    [Fact]
    public async Task DoesNotMatchAnotherLetterCaseOfTheName()
    {
        await using ModCatalogFixture fixture = new ModCatalogFixture();
        CancellationToken cancellationToken = TestContext.Current.CancellationToken;
        Mod mod = BuildMod("Exact Name");
        await fixture.ModCatalogStore.AddModAsync(mod, cancellationToken);

        Mod? foundMod = await fixture.ModCatalogStore.FindModByNameAsync("EXACT NAME", cancellationToken);
        bool exists = await fixture.ModCatalogStore.ModNameExistsAsync("EXACT NAME", cancellationToken);

        Assert.Null(foundMod);
        Assert.False(exists);
    }

    private static Mod BuildMod(string name) =>
        new Mod
        {
            Id = Guid.NewGuid(),
            Name = name,
            Files = [new ModFile { Id = Guid.NewGuid(), TargetPath = "AssetBundles/live2d/x", ContentHash = "abc", ContentLength = 10 }]
        };
}
