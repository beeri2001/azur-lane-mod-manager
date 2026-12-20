namespace AzurLaneModManager.ApiContract.ModGroups;

/// <summary>
/// The mods to add to a group, and the ones the user agreed to lose for them.
/// </summary>
public class ModGroupAddition
{
    public List<Guid> ModIds { get; set; } = [];

    /// <summary>
    /// The mods in the group that may leave it, because they change the same game files as a new one.
    /// One that is not in the way stays in the group.
    /// </summary>
    public List<Guid> ReplacedModIds { get; set; } = [];
}
