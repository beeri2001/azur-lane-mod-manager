using AzurLaneModManager.Mods.Groups;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;

namespace AzurLaneModManager.Mods.Data;

/// <summary>
/// Reads and changes the mod groups (<see cref="ModGroup"/>) in the catalog.
/// Removing a mod from the catalog takes it out of its groups by itself.
/// </summary>
public sealed class ModGroupStore
{
    private readonly ModCatalogDatabase _database;

    public ModGroupStore(ModCatalogDatabase database)
    {
        _database = database;
    }

    /// <summary>
    /// Every group with its members.
    /// </summary>
    public async Task<IReadOnlyList<ModGroup>> GetGroupsAsync(CancellationToken cancellationToken = default)
    {
        await using ModCatalogDbContext database = await _database.OpenForReadingAsync(cancellationToken);

        IQueryable<ModGroup> query =
            from modGroup in database.ModGroups
                .Include(entity => entity.Members)
                .AsNoTracking()
            orderby modGroup.Kind
            select modGroup;

        return await query.ToListAsync(cancellationToken);
    }

    /// <summary>
    /// Add mods to a group, all of them or none; a mod that already is in it keeps the time it was added.
    /// When the group does not allow overlapping mods (<see cref="ModGroup.AllowsOverlappingMods"/>), the members that change the same game files as a new mod leave it if
    ///  all of them are in <paramref name="replacedModIds"/>; otherwise nothing changes and they are returned.
    /// </summary>
    public async Task<ModGroupAddResult> AddModsAsync(
        Guid groupId, IReadOnlyList<Guid> modIds, IReadOnlyList<Guid> replacedModIds, CancellationToken cancellationToken = default)
    {
        await using ModCatalogDbContext database = await _database.OpenAsync(cancellationToken);
        // From the checks on: another add to the group, or a mod's edit or removal, may not come between them and the insert.
        await using IDbContextTransaction transaction = await database.Database.BeginTransactionAsync(cancellationToken);

        ModGroup? modGroup = await FindGroupWithMembersAsync(database, groupId, cancellationToken);
        if (modGroup is null)
            return new ModGroupAddResult(ModGroupMemberChange.NoSuchGroup);

        List<Guid> selectedModIds = modIds.Distinct().ToList();
        if (await CountModsAsync(database, selectedModIds, cancellationToken) != selectedModIds.Count)
            return new ModGroupAddResult(ModGroupMemberChange.NoSuchMod);

        List<Guid> memberIds = modGroup.Members.Select(member => member.ModId).ToList();
        List<Guid> newModIds = selectedModIds.Except(memberIds).ToList();

        if (!modGroup.AllowsOverlappingMods)
        {
            List<Guid> otherModIds = selectedModIds.Union(memberIds).ToList();
            List<ModOverlap> overlaps = await FindOverlapsAsync(database, newModIds, otherModIds, cancellationToken);
            List<Guid> overlappingMemberIds = FindOverlappingMemberIds(overlaps, selectedModIds);
            List<Guid> clashingModIds = FindClashingModIds(overlaps, selectedModIds);

            if (clashingModIds.Count > 0 || overlappingMemberIds.Except(replacedModIds).Any())
                return new ModGroupAddResult(ModGroupMemberChange.Overlaps, overlappingMemberIds, clashingModIds);

            modGroup.Members.RemoveAll(member => overlappingMemberIds.Contains(member.ModId));
        }

        DateTime addedAt = DateTime.UtcNow;
        foreach (Guid newModId in newModIds)
            database.ModGroupMembers.Add(new ModGroupMember { GroupId = groupId, ModId = newModId, AddedAt = addedAt });

        await database.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);

        return new ModGroupAddResult(ModGroupMemberChange.Done);
    }

    /// <summary>
    /// The members that would have to leave the groups of the mod with <paramref name="modId"/> if an edit added files at <paramref name="addedTargetPaths"/> to it.
    /// Groups that allow overlapping mods are left out.
    /// </summary>
    public async Task<IReadOnlyList<ModGroupOverlap>> FindEditOverlapsAsync(
        Guid modId, IReadOnlyList<string> addedTargetPaths, CancellationToken cancellationToken = default)
    {
        await using ModCatalogDbContext database = await _database.OpenForReadingAsync(cancellationToken);

        return CreateOverlaps(await FindEditOverlappingMembersAsync(database, modId, addedTargetPaths, cancellationToken));
    }

    /// <summary>
    /// Take a mod out of a group; a mod that is not in it changes nothing.
    /// </summary>
    public async Task<ModGroupMemberChange> RemoveModAsync(Guid groupId, Guid modId, CancellationToken cancellationToken = default)
    {
        await using ModCatalogDbContext database = await _database.OpenAsync(cancellationToken);

        if (await database.ModGroups.FindAsync([groupId], cancellationToken) is null)
            return ModGroupMemberChange.NoSuchGroup;

        IQueryable<ModGroupMember> query =
            from member in database.ModGroupMembers
            where member.GroupId == groupId
            where member.ModId == modId
            select member;

        await query.ExecuteDeleteAsync(cancellationToken);

        return ModGroupMemberChange.Done;
    }

    /// <summary>
    /// The memberships behind <see cref="FindEditOverlapsAsync"/>.
    /// Also used by <see cref="ModCatalogStore"/>, which removes them in the same step as it saves the edited mod.
    /// </summary>
    internal static async Task<List<ModGroupMember>> FindEditOverlappingMembersAsync(
        ModCatalogDbContext database, Guid modId, IReadOnlyList<string> addedTargetPaths, CancellationToken cancellationToken)
    {
        IQueryable<ModGroupMember> query =
            from editedMember in database.ModGroupMembers
            join modGroup in database.ModGroups on editedMember.GroupId equals modGroup.Id
            join member in database.ModGroupMembers on modGroup.Id equals member.GroupId
            join file in database.ModFiles on member.ModId equals file.ModId
            where editedMember.ModId == modId
            where !modGroup.AllowsOverlappingMods
            where member.ModId != modId
            where addedTargetPaths.Contains(file.TargetPath)
            select member;

        return await query.Distinct().ToListAsync(cancellationToken);
    }

    /// <summary>
    /// The mods of <paramref name="members"/> by their group.
    /// </summary>
    internal static List<ModGroupOverlap> CreateOverlaps(IReadOnlyList<ModGroupMember> members)
    {
        IEnumerable<ModGroupOverlap> query =
            from member in members
            group member.ModId by member.GroupId into modIds
            select new ModGroupOverlap { GroupId = modIds.Key, ModIds = modIds.ToList() };

        return query.ToList();
    }

    private static async Task<ModGroup?> FindGroupWithMembersAsync(ModCatalogDbContext database, Guid groupId, CancellationToken cancellationToken)
    {
        IQueryable<ModGroup> query =
            from modGroup in database.ModGroups.Include(entity => entity.Members)
            where modGroup.Id == groupId
            select modGroup;

        return await query.FirstOrDefaultAsync(cancellationToken);
    }

    private static async Task<int> CountModsAsync(ModCatalogDbContext database, List<Guid> modIds, CancellationToken cancellationToken)
    {
        IQueryable<Mod> query =
            from mod in database.Mods
            where modIds.Contains(mod.Id)
            select mod;

        return await query.CountAsync(cancellationToken);
    }

    // Every pair of a new mod and one of the other mods that change the same game file.
    private static async Task<List<ModOverlap>> FindOverlapsAsync(
        ModCatalogDbContext database, List<Guid> newModIds, List<Guid> otherModIds, CancellationToken cancellationToken)
    {
        IQueryable<ModOverlap> query =
            from newFile in database.ModFiles
            join otherFile in database.ModFiles on newFile.TargetPath equals otherFile.TargetPath
            where newModIds.Contains(newFile.ModId)
            where otherModIds.Contains(otherFile.ModId)
            where newFile.ModId != otherFile.ModId
            select new ModOverlap { NewModId = newFile.ModId, OtherModId = otherFile.ModId };

        return await query.Distinct().ToListAsync(cancellationToken);
    }

    private static List<Guid> FindOverlappingMemberIds(List<ModOverlap> overlaps, List<Guid> selectedModIds)
    {
        IEnumerable<Guid> query =
            from overlap in overlaps
            where !selectedModIds.Contains(overlap.OtherModId)
            select overlap.OtherModId;

        return query.Distinct().ToList();
    }

    // A selected mod that is in the group already can clash too: the user wants it there, so it is not one of the members that could leave.
    private static List<Guid> FindClashingModIds(List<ModOverlap> overlaps, List<Guid> selectedModIds)
    {
        IEnumerable<Guid> query =
            from overlap in overlaps
            where selectedModIds.Contains(overlap.OtherModId)
            from modId in new[] { overlap.NewModId, overlap.OtherModId }
            select modId;

        return query.Distinct().ToList();
    }

    private sealed class ModOverlap
    {
        public Guid NewModId { get; init; }

        public Guid OtherModId { get; init; }
    }
}
