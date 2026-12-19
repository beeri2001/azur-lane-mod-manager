namespace AzurLaneModManager.ApiContract.ModGroups;

/// <summary>
/// Why mods were not added to a group: mods change the same game files, and the group does not allow that.
/// </summary>
public class ModGroupAddConflict
{
    /// <summary>
    /// The mods in the group that would have to leave it, which the user can agree to (<see cref="ModGroupAddition.ReplacedModIds"/>).
    /// </summary>
    public List<Guid> OverlappingMemberIds { get; set; } = [];

    /// <summary>
    /// The mods to add that change the same game files as each other: they cannot be added together, whatever the user agrees to.
    /// </summary>
    public List<Guid> ClashingModIds { get; set; } = [];
}
