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
    /// Add a mod to a group; a mod that already is in it keeps the time it was added.
    /// </summary>
    public async Task<ModGroupMemberChange> AddModAsync(Guid groupId, Guid modId, CancellationToken cancellationToken = default)
    {
        await using ModCatalogDbContext database = await _database.OpenAsync(cancellationToken);
        // From the checks on: a second add of the same mod, or the mod's removal, may not come between them and the insert.
        await using IDbContextTransaction transaction = await database.Database.BeginTransactionAsync(cancellationToken);

        if (await database.ModGroups.FindAsync([groupId], cancellationToken) is null)
            return ModGroupMemberChange.NoSuchGroup;

        if (await database.Mods.FindAsync([modId], cancellationToken) is null)
            return ModGroupMemberChange.NoSuchMod;

        if (await database.ModGroupMembers.FindAsync([groupId, modId], cancellationToken) is not null)
            return ModGroupMemberChange.Done;

        database.ModGroupMembers.Add(new ModGroupMember { GroupId = groupId, ModId = modId, AddedAt = DateTime.UtcNow });
        await database.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);

        return ModGroupMemberChange.Done;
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
}
