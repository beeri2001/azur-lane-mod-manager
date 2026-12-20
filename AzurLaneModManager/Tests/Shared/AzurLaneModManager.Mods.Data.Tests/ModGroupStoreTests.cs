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
        Assert.False(favourites.AllowsOverlappingMods);
    }

    [Fact]
    public async Task RemovingAModFromTheCatalogTakesItOutOfEveryGroup()
    {
        await using ModCatalogFixture fixture = new ModCatalogFixture();
        CancellationToken cancellationToken = TestContext.Current.CancellationToken;
        Mod mod = await AddModAsync(fixture, "Grouped mod", cancellationToken);
        Guid favouritesId = await GetFavouritesIdAsync(fixture, cancellationToken);
        Guid otherGroupId = await AddGroupAsync(fixture, "Other group", cancellationToken);
        await fixture.ModGroupStore.AddModsAsync(favouritesId, [mod.Id], [], cancellationToken);
        await fixture.ModGroupStore.AddModsAsync(otherGroupId, [mod.Id], [], cancellationToken);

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
        await fixture.ModGroupStore.AddModsAsync(favouritesId, [mod.Id], [], cancellationToken);
        await fixture.ModGroupStore.AddModsAsync(otherGroupId, [mod.Id], [], cancellationToken);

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

        ModGroupAddResult[] results = await Task.WhenAll(
            Enumerable.Range(0, 8).Select(_ => fixture.ModGroupStore.AddModsAsync(favouritesId, [mod.Id], [], cancellationToken)));
        IReadOnlyList<ModGroup> groups = await fixture.ModGroupStore.GetGroupsAsync(cancellationToken);

        Assert.All(results, result => Assert.Equal(ModGroupMemberChange.Done, result.Change));
        Assert.Single(Assert.Single(groups).Members);
    }

    [Fact]
    public async Task RefusesAModThatSharesAFileWithTheGroupAndNamesTheModsInTheWay()
    {
        await using ModCatalogFixture fixture = new ModCatalogFixture();
        CancellationToken cancellationToken = TestContext.Current.CancellationToken;
        Mod firstMember = await AddModAsync(fixture, "First member", cancellationToken, "painting/a", "painting/shared_1");
        Mod secondMember = await AddModAsync(fixture, "Second member", cancellationToken, "painting/shared_2", "painting/shared_3");
        Mod otherMember = await AddModAsync(fixture, "Other member", cancellationToken, "painting/b");
        Mod newMod = await AddModAsync(fixture, "New mod", cancellationToken, "painting/shared_1", "painting/shared_2", "painting/shared_3");
        Guid favouritesId = await GetFavouritesIdAsync(fixture, cancellationToken);
        await fixture.ModGroupStore.AddModsAsync(favouritesId, [firstMember.Id, secondMember.Id, otherMember.Id], [], cancellationToken);

        ModGroupAddResult result = await fixture.ModGroupStore.AddModsAsync(favouritesId, [newMod.Id], [], cancellationToken);

        Assert.Equal(ModGroupMemberChange.Overlaps, result.Change);
        Assert.Equal(new[] { firstMember.Id, secondMember.Id }.Order(), result.OverlappingMemberIds.Order());
        Assert.Equal(new[] { firstMember.Id, secondMember.Id, otherMember.Id }.Order(), await GetMemberIdsAsync(fixture, favouritesId, cancellationToken));
    }

    [Fact]
    public async Task ReplacesTheModsInTheWayOnlyInThatGroup()
    {
        await using ModCatalogFixture fixture = new ModCatalogFixture();
        CancellationToken cancellationToken = TestContext.Current.CancellationToken;
        Mod replacedMod = await AddModAsync(fixture, "Replaced mod", cancellationToken, "painting/shared", "painting/a");
        Mod keptMod = await AddModAsync(fixture, "Kept mod", cancellationToken, "painting/b");
        Mod newMod = await AddModAsync(fixture, "New mod", cancellationToken, "painting/shared");
        Guid favouritesId = await GetFavouritesIdAsync(fixture, cancellationToken);
        Guid otherGroupId = await AddGroupAsync(fixture, "Other group", cancellationToken);
        await fixture.ModGroupStore.AddModsAsync(favouritesId, [replacedMod.Id], [], cancellationToken);
        await fixture.ModGroupStore.AddModsAsync(favouritesId, [keptMod.Id], [], cancellationToken);
        await fixture.ModGroupStore.AddModsAsync(otherGroupId, [replacedMod.Id], [], cancellationToken);

        ModGroupAddResult result = await fixture.ModGroupStore.AddModsAsync(favouritesId, [newMod.Id], [replacedMod.Id], cancellationToken);

        Assert.Equal(ModGroupMemberChange.Done, result.Change);
        Assert.Equal(new[] { keptMod.Id, newMod.Id }.Order(), await GetMemberIdsAsync(fixture, favouritesId, cancellationToken));
        Assert.Equal([replacedMod.Id], await GetMemberIdsAsync(fixture, otherGroupId, cancellationToken));
    }

    [Fact]
    public async Task RemovesNothingWhenAnotherModGotInTheWayAfterTheUserAgreed()
    {
        await using ModCatalogFixture fixture = new ModCatalogFixture();
        CancellationToken cancellationToken = TestContext.Current.CancellationToken;
        Mod agreedMod = await AddModAsync(fixture, "Agreed mod", cancellationToken, "painting/a");
        Mod laterMod = await AddModAsync(fixture, "Later mod", cancellationToken, "painting/b");
        Mod newMod = await AddModAsync(fixture, "New mod", cancellationToken, "painting/a", "painting/b");
        Guid favouritesId = await GetFavouritesIdAsync(fixture, cancellationToken);
        await fixture.ModGroupStore.AddModsAsync(favouritesId, [agreedMod.Id], [], cancellationToken);
        ModGroupAddResult warning = await fixture.ModGroupStore.AddModsAsync(favouritesId, [newMod.Id], [], cancellationToken);
        await fixture.ModGroupStore.AddModsAsync(favouritesId, [laterMod.Id], [], cancellationToken);

        ModGroupAddResult result = await fixture.ModGroupStore.AddModsAsync(favouritesId, [newMod.Id], warning.OverlappingMemberIds, cancellationToken);

        Assert.Equal([agreedMod.Id], warning.OverlappingMemberIds);
        Assert.Equal(ModGroupMemberChange.Overlaps, result.Change);
        Assert.Equal(new[] { agreedMod.Id, laterMod.Id }.Order(), result.OverlappingMemberIds.Order());
        Assert.Equal(new[] { agreedMod.Id, laterMod.Id }.Order(), await GetMemberIdsAsync(fixture, favouritesId, cancellationToken));
    }

    [Fact]
    public async Task KeepsAnAgreedModThatIsNotInTheWay()
    {
        await using ModCatalogFixture fixture = new ModCatalogFixture();
        CancellationToken cancellationToken = TestContext.Current.CancellationToken;
        Mod member = await AddModAsync(fixture, "Member", cancellationToken, "painting/a");
        Mod newMod = await AddModAsync(fixture, "New mod", cancellationToken, "painting/b");
        Guid favouritesId = await GetFavouritesIdAsync(fixture, cancellationToken);
        await fixture.ModGroupStore.AddModsAsync(favouritesId, [member.Id], [], cancellationToken);

        ModGroupAddResult result = await fixture.ModGroupStore.AddModsAsync(favouritesId, [newMod.Id], [member.Id], cancellationToken);

        Assert.Equal(ModGroupMemberChange.Done, result.Change);
        Assert.Equal(new[] { member.Id, newMod.Id }.Order(), await GetMemberIdsAsync(fixture, favouritesId, cancellationToken));
    }

    [Fact]
    public async Task AddsNoneOfSeveralModsWhenOneCannotBeAdded()
    {
        await using ModCatalogFixture fixture = new ModCatalogFixture();
        CancellationToken cancellationToken = TestContext.Current.CancellationToken;
        Mod member = await AddModAsync(fixture, "Member", cancellationToken, "painting/a");
        Mod overlappingMod = await AddModAsync(fixture, "Overlapping mod", cancellationToken, "painting/a");
        Mod freeMod = await AddModAsync(fixture, "Free mod", cancellationToken, "painting/b");
        Guid favouritesId = await GetFavouritesIdAsync(fixture, cancellationToken);
        await fixture.ModGroupStore.AddModsAsync(favouritesId, [member.Id], [], cancellationToken);

        ModGroupAddResult overlapping = await fixture.ModGroupStore.AddModsAsync(favouritesId, [freeMod.Id, overlappingMod.Id], [], cancellationToken);
        ModGroupAddResult missing = await fixture.ModGroupStore.AddModsAsync(favouritesId, [freeMod.Id, Guid.NewGuid()], [], cancellationToken);

        Assert.Equal(ModGroupMemberChange.Overlaps, overlapping.Change);
        Assert.Equal([member.Id], overlapping.OverlappingMemberIds);
        Assert.Empty(overlapping.ClashingModIds);
        Assert.Equal(ModGroupMemberChange.NoSuchMod, missing.Change);
        Assert.Equal([member.Id], await GetMemberIdsAsync(fixture, favouritesId, cancellationToken));
    }

    [Fact]
    public async Task SelectedModsThatShareAFileWithEachOtherCannotBeAgreedTo()
    {
        await using ModCatalogFixture fixture = new ModCatalogFixture();
        CancellationToken cancellationToken = TestContext.Current.CancellationToken;
        Mod selectedMember = await AddModAsync(fixture, "Selected member", cancellationToken, "painting/a");
        Mod otherMember = await AddModAsync(fixture, "Other member", cancellationToken, "painting/b");
        Mod clashingMod = await AddModAsync(fixture, "Clashing mod", cancellationToken, "painting/a", "painting/b");
        Mod freeMod = await AddModAsync(fixture, "Free mod", cancellationToken, "painting/c");
        Guid favouritesId = await GetFavouritesIdAsync(fixture, cancellationToken);
        await fixture.ModGroupStore.AddModsAsync(favouritesId, [selectedMember.Id, otherMember.Id], [], cancellationToken);

        ModGroupAddResult result = await fixture.ModGroupStore.AddModsAsync(
            favouritesId, [selectedMember.Id, clashingMod.Id, freeMod.Id], [selectedMember.Id, otherMember.Id], cancellationToken);

        Assert.Equal(ModGroupMemberChange.Overlaps, result.Change);
        Assert.Equal([otherMember.Id], result.OverlappingMemberIds);
        Assert.Equal(new[] { selectedMember.Id, clashingMod.Id }.Order(), result.ClashingModIds.Order());
        Assert.Equal(new[] { selectedMember.Id, otherMember.Id }.Order(), await GetMemberIdsAsync(fixture, favouritesId, cancellationToken));
    }

    [Fact]
    public async Task AGroupThatAllowsOverlappingModsTakesThem()
    {
        await using ModCatalogFixture fixture = new ModCatalogFixture();
        CancellationToken cancellationToken = TestContext.Current.CancellationToken;
        Mod firstMod = await AddModAsync(fixture, "First mod", cancellationToken, "painting/shared");
        Mod secondMod = await AddModAsync(fixture, "Second mod", cancellationToken, "painting/shared");
        Guid groupId = await AddGroupAsync(fixture, "Overlaps allowed", cancellationToken, allowsOverlappingMods: true);

        ModGroupAddResult result = await fixture.ModGroupStore.AddModsAsync(groupId, [firstMod.Id, secondMod.Id], [], cancellationToken);

        Assert.Equal(ModGroupMemberChange.Done, result.Change);
        Assert.Equal(new[] { firstMod.Id, secondMod.Id }.Order(), await GetMemberIdsAsync(fixture, groupId, cancellationToken));
    }

    [Fact]
    public async Task SavingAnEditedModNeedsTheAgreementForEveryGroupItOverlapsIn()
    {
        await using ModCatalogFixture fixture = new ModCatalogFixture();
        CancellationToken cancellationToken = TestContext.Current.CancellationToken;
        Mod mod = await AddModAsync(fixture, "Edited mod", cancellationToken, "painting/a");
        Mod otherMod = await AddModAsync(fixture, "Other mod", cancellationToken, "painting/b");
        Guid favouritesId = await GetFavouritesIdAsync(fixture, cancellationToken);
        Guid otherGroupId = await AddGroupAsync(fixture, "Other group", cancellationToken);
        Guid allowingGroupId = await AddGroupAsync(fixture, "Overlaps allowed", cancellationToken, allowsOverlappingMods: true);
        Guid groupWithoutTheModId = await AddGroupAsync(fixture, "Without the edited mod", cancellationToken);
        foreach (Guid groupId in new[] { favouritesId, otherGroupId, allowingGroupId })
            await fixture.ModGroupStore.AddModsAsync(groupId, [mod.Id, otherMod.Id], [], cancellationToken);

        await fixture.ModGroupStore.AddModsAsync(groupWithoutTheModId, [otherMod.Id], [], cancellationToken);
        mod.Files = [mod.Files[0], BuildFile("painting/b")];
        ModGroupOverlap favouritesOverlap = new ModGroupOverlap { GroupId = favouritesId, ModIds = [otherMod.Id] };
        ModGroupOverlap otherGroupOverlap = new ModGroupOverlap { GroupId = otherGroupId, ModIds = [otherMod.Id] };

        IReadOnlyList<ModGroupOverlap> refusedOverlaps = await fixture.ModCatalogStore.SaveEditedModAsync(mod, [favouritesOverlap], cancellationToken);
        Mod? refusedMod = await fixture.ModCatalogStore.GetModAsync(mod.Id, cancellationToken);
        IReadOnlyList<ModGroupOverlap> remainingOverlaps =
            await fixture.ModCatalogStore.SaveEditedModAsync(mod, [favouritesOverlap, otherGroupOverlap], cancellationToken);
        Mod? savedMod = await fixture.ModCatalogStore.GetModAsync(mod.Id, cancellationToken);

        Assert.Equal(new[] { favouritesId, otherGroupId }.Order(), refusedOverlaps.Select(overlap => overlap.GroupId).Order());
        Assert.All(refusedOverlaps, overlap => Assert.Equal([otherMod.Id], overlap.ModIds));
        Assert.Single(refusedMod!.Files);
        Assert.Empty(remainingOverlaps);
        Assert.Equal(2, savedMod!.Files.Count);
        Assert.Equal([mod.Id], await GetMemberIdsAsync(fixture, favouritesId, cancellationToken));
        Assert.Equal([mod.Id], await GetMemberIdsAsync(fixture, otherGroupId, cancellationToken));
        Assert.Equal(new[] { mod.Id, otherMod.Id }.Order(), await GetMemberIdsAsync(fixture, allowingGroupId, cancellationToken));
        Assert.Equal([otherMod.Id], await GetMemberIdsAsync(fixture, groupWithoutTheModId, cancellationToken));
    }

    [Fact]
    public async Task AnEditThatAddsNoFilesIsSavedAlsoWhenTheModOverlapsAlready()
    {
        await using ModCatalogFixture fixture = new ModCatalogFixture();
        CancellationToken cancellationToken = TestContext.Current.CancellationToken;
        Mod mod = await AddModAsync(fixture, "Old name", cancellationToken, "painting/shared");
        Mod otherMod = await AddModAsync(fixture, "Other mod", cancellationToken, "painting/shared");
        Guid favouritesId = await GetFavouritesIdAsync(fixture, cancellationToken);
        // The store refuses overlapping members, so they are written straight into the catalog.
        await using (ModCatalogDbContext database = await fixture.Database.OpenAsync(cancellationToken))
        {
            foreach (Guid modId in new[] { mod.Id, otherMod.Id })
                database.ModGroupMembers.Add(new ModGroupMember { GroupId = favouritesId, ModId = modId, AddedAt = DateTime.UtcNow });

            await database.SaveChangesAsync(cancellationToken);
        }

        mod.Name = "New name";
        mod.Files = [BuildFile("painting/shared")];

        IReadOnlyList<ModGroupOverlap> refusedOverlaps = await fixture.ModCatalogStore.SaveEditedModAsync(mod, [], cancellationToken);
        Mod? savedMod = await fixture.ModCatalogStore.GetModAsync(mod.Id, cancellationToken);

        Assert.Empty(refusedOverlaps);
        Assert.Equal("New name", savedMod!.Name);
        Assert.Equal(new[] { mod.Id, otherMod.Id }.Order(), await GetMemberIdsAsync(fixture, favouritesId, cancellationToken));
    }

    [Fact]
    public async Task TheCopyFollowsTheApisGroupsAndLeavesOutModsItDoesNotHave()
    {
        await using ModCatalogFixture fixture = new ModCatalogFixture();
        CancellationToken cancellationToken = TestContext.Current.CancellationToken;
        Mod staysMember = await AddModAsync(fixture, "Stays a favourite", cancellationToken);
        Mod leaves = await AddModAsync(fixture, "Leaves", cancellationToken);
        Mod joins = await AddModAsync(fixture, "Joins", cancellationToken);
        Guid favouritesId = await GetFavouritesIdAsync(fixture, cancellationToken);
        Guid goneGroupId = await AddGroupAsync(fixture, "Gone group", cancellationToken);
        await fixture.ModGroupStore.AddModsAsync(favouritesId, [staysMember.Id, leaves.Id], [], cancellationToken);
        DateTime addedAt = new DateTime(2026, 12, 19, 12, 0, 0, DateTimeKind.Utc);
        ModGroup apiFavourites = new ModGroup
        {
            Id = favouritesId,
            Name = "Renamed",
            Kind = ModGroupKind.Favourites,
            Members =
            [
                new ModGroupMember { GroupId = favouritesId, ModId = staysMember.Id, AddedAt = addedAt },
                new ModGroupMember { GroupId = favouritesId, ModId = joins.Id, AddedAt = addedAt },
                new ModGroupMember { GroupId = favouritesId, ModId = Guid.NewGuid(), AddedAt = addedAt }
            ]
        };
        ModGroup newGroup = new ModGroup
        {
            Id = Guid.NewGuid(),
            Name = "New group",
            Kind = ModGroupKind.Custom,
            AllowsOverlappingMods = true,
            Members = []
        };
        newGroup.Members.Add(new ModGroupMember { GroupId = newGroup.Id, ModId = leaves.Id, AddedAt = addedAt });

        await fixture.ModGroupStore.ReplaceGroupsAsync([apiFavourites, newGroup], cancellationToken);
        await fixture.ModGroupStore.ReplaceGroupsAsync([apiFavourites, newGroup], cancellationToken);
        IReadOnlyList<ModGroup> groups = await fixture.ModGroupStore.GetGroupsAsync(cancellationToken);

        Assert.DoesNotContain(groups, group => group.Id == goneGroupId);
        Assert.Equal(2, groups.Count);
        ModGroup favourites = groups.Single(group => group.Id == favouritesId);
        Assert.Equal("Renamed", favourites.Name);
        Assert.Equal(new[] { staysMember.Id, joins.Id }.Order(), favourites.Members.Select(member => member.ModId).Order());
        Assert.All(favourites.Members, member => Assert.Equal(addedAt, member.AddedAt));
        ModGroup copiedNewGroup = groups.Single(group => group.Id == newGroup.Id);
        Assert.True(copiedNewGroup.AllowsOverlappingMods);
        Assert.Equal(leaves.Id, Assert.Single(copiedNewGroup.Members).ModId);
    }

    private static async Task<Mod> AddModAsync(ModCatalogFixture fixture, string name, CancellationToken cancellationToken, params string[] targetPaths)
    {
        Mod mod = new Mod
        {
            Id = Guid.NewGuid(),
            Name = name,
            Files = targetPaths.Select(BuildFile).ToList()
        };
        await fixture.ModCatalogStore.AddModAsync(mod, cancellationToken);

        return mod;
    }

    private static ModFile BuildFile(string targetPath) =>
        new ModFile { Id = Guid.NewGuid(), TargetPath = targetPath, ContentHash = "abc", ContentLength = 10 };

    private static async Task<IEnumerable<Guid>> GetMemberIdsAsync(ModCatalogFixture fixture, Guid groupId, CancellationToken cancellationToken) =>
        (await fixture.ModGroupStore.GetGroupsAsync(cancellationToken)).Single(group => group.Id == groupId).Members.Select(member => member.ModId).Order();

    private static async Task<Guid> GetFavouritesIdAsync(ModCatalogFixture fixture, CancellationToken cancellationToken) =>
        (await fixture.ModGroupStore.GetGroupsAsync(cancellationToken)).Single(group => group.Kind == ModGroupKind.Favourites).Id;

    // No store method creates groups yet, so a second one is written straight into the catalog.
    private static async Task<Guid> AddGroupAsync(
        ModCatalogFixture fixture, string name, CancellationToken cancellationToken, bool allowsOverlappingMods = false)
    {
        ModGroup group = new ModGroup { Id = Guid.NewGuid(), Name = name, Kind = ModGroupKind.Custom, AllowsOverlappingMods = allowsOverlappingMods };
        await using ModCatalogDbContext database = await fixture.Database.OpenAsync(cancellationToken);
        database.ModGroups.Add(group);
        await database.SaveChangesAsync(cancellationToken);

        return group.Id;
    }
}
