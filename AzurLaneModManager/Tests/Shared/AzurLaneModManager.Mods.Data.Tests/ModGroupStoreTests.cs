using AzurLaneModManager.Databases;
using AzurLaneModManager.Mods.Files;
using AzurLaneModManager.Mods.Groups;
using AzurLaneModManager.Tests.Support.Catalogs;

namespace AzurLaneModManager.Mods.Data.Tests;

public sealed class ModGroupStoreTests
{
    [Fact]
    public async Task ACatalogFromBeforeTheGroupsGetsTheFavourites()
    {
        await using ModCatalogFixture fixture = new ModCatalogFixture();
        CancellationToken cancellationToken = TestContext.Current.CancellationToken;
        await DatabaseMigrations.CreateBeforeMigrationsAsync<ModCatalogDbContext>(fixture.DatabasePath, DatabaseSchemas.ModCatalog, cancellationToken);

        IReadOnlyList<ModGroup> groups = await fixture.ModGroupStore.GetGroupsAsync(cancellationToken);

        ModGroup favourites = Assert.Single(groups);
        Assert.Equal(ModGroupKind.Favourites, favourites.Kind);
        Assert.Equal("Favourites", favourites.Name);
    }

    [Fact]
    public async Task RemovingAModFromTheCatalogTakesItOutOfEveryGroup()
    {
        await using ModCatalogFixture fixture = new ModCatalogFixture();
        CancellationToken cancellationToken = TestContext.Current.CancellationToken;
        Mod mod = await AddModAsync(fixture, "Grouped mod", cancellationToken);
        Guid favouritesId = await GetFavouritesIdAsync(fixture, cancellationToken);
        Guid otherGroupId = await AddGroupAsync(fixture, "Other group", cancellationToken);
        await fixture.ModGroupStore.AddModAsync(favouritesId, mod.Id, cancellationToken);
        await fixture.ModGroupStore.AddModAsync(otherGroupId, mod.Id, cancellationToken);

        await fixture.ModCatalogStore.RemoveModAsync(mod.Id, cancellationToken);
        IReadOnlyList<ModGroup> groups = await fixture.ModGroupStore.GetGroupsAsync(cancellationToken);

        Assert.Equal(2, groups.Count);
        Assert.All(groups, group => Assert.Empty(group.Members));
    }

    [Fact]
    public async Task TakingAModOutOfOneGroupLeavesItInTheOthers()
    {
        await using ModCatalogFixture fixture = new ModCatalogFixture();
        CancellationToken cancellationToken = TestContext.Current.CancellationToken;
        Mod mod = await AddModAsync(fixture, "Grouped mod", cancellationToken);
        Guid favouritesId = await GetFavouritesIdAsync(fixture, cancellationToken);
        Guid otherGroupId = await AddGroupAsync(fixture, "Other group", cancellationToken);
        await fixture.ModGroupStore.AddModAsync(favouritesId, mod.Id, cancellationToken);
        await fixture.ModGroupStore.AddModAsync(otherGroupId, mod.Id, cancellationToken);

        ModGroupMemberChange change = await fixture.ModGroupStore.RemoveModAsync(favouritesId, mod.Id, cancellationToken);
        IReadOnlyList<ModGroup> groups = await fixture.ModGroupStore.GetGroupsAsync(cancellationToken);

        Assert.Equal(ModGroupMemberChange.Done, change);
        Assert.Empty(groups.Single(group => group.Id == favouritesId).Members);
        Assert.Equal(mod.Id, Assert.Single(groups.Single(group => group.Id == otherGroupId).Members).ModId);
    }

    [Fact]
    public async Task AddingTheSameModAtOnceKeepsItInTheGroupOnce()
    {
        await using ModCatalogFixture fixture = new ModCatalogFixture();
        CancellationToken cancellationToken = TestContext.Current.CancellationToken;
        Mod mod = await AddModAsync(fixture, "Tapped twice", cancellationToken);
        Guid favouritesId = await GetFavouritesIdAsync(fixture, cancellationToken);

        ModGroupMemberChange[] changes = await Task.WhenAll(
            Enumerable.Range(0, 8).Select(_ => fixture.ModGroupStore.AddModAsync(favouritesId, mod.Id, cancellationToken)));
        IReadOnlyList<ModGroup> groups = await fixture.ModGroupStore.GetGroupsAsync(cancellationToken);

        Assert.All(changes, change => Assert.Equal(ModGroupMemberChange.Done, change));
        Assert.Single(Assert.Single(groups).Members);
    }

    private static async Task<Mod> AddModAsync(ModCatalogFixture fixture, string name, CancellationToken cancellationToken)
    {
        Mod mod = new Mod
        {
            Id = Guid.NewGuid(),
            Name = name,
            Files = [new ModFile { Id = Guid.NewGuid(), TargetPath = "AssetBundles/painting/test_1", ContentHash = "abc", ContentLength = 10 }]
        };
        await fixture.ModCatalogStore.AddModAsync(mod, cancellationToken);

        return mod;
    }

    private static async Task<Guid> GetFavouritesIdAsync(ModCatalogFixture fixture, CancellationToken cancellationToken) =>
        (await fixture.ModGroupStore.GetGroupsAsync(cancellationToken)).Single(group => group.Kind == ModGroupKind.Favourites).Id;

    // No store method makes groups yet, so a second one is written straight into the catalog.
    private static async Task<Guid> AddGroupAsync(ModCatalogFixture fixture, string name, CancellationToken cancellationToken)
    {
        ModGroup group = new ModGroup { Id = Guid.NewGuid(), Name = name, Kind = ModGroupKind.Custom };
        await using ModCatalogDbContext database = await fixture.Database.OpenAsync(cancellationToken);
        database.ModGroups.Add(group);
        await database.SaveChangesAsync(cancellationToken);

        return group.Id;
    }
}
