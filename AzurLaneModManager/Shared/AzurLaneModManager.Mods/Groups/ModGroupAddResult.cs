namespace AzurLaneModManager.Mods.Groups;

/// <summary>
/// How adding mods to a group went, and which mods were in the way.
/// </summary>
public sealed class ModGroupAddResult
{
    public ModGroupMemberChange Change { get; }

    /// <summary>
    /// The mods in the group that change the same game files as a new one, and would have to leave it.
    /// Only filled for <see cref="ModGroupMemberChange.Overlaps"/>.
    /// </summary>
    public IReadOnlyList<Guid> OverlappingMemberIds { get; }

    /// <summary>
    /// The mods to add that change the same game files as each other, so they cannot all be in the group.
    /// Only filled for <see cref="ModGroupMemberChange.Overlaps"/>.
    /// </summary>
    public IReadOnlyList<Guid> ClashingModIds { get; }

    public ModGroupAddResult(ModGroupMemberChange change)
    {
        Change = change;

        OverlappingMemberIds = [];
        ClashingModIds = [];
    }

    public ModGroupAddResult(ModGroupMemberChange change, IReadOnlyList<Guid> overlappingMemberIds, IReadOnlyList<Guid> clashingModIds)
    {
        Change = change;
        OverlappingMemberIds = overlappingMemberIds;
        ClashingModIds = clashingModIds;
    }
}
