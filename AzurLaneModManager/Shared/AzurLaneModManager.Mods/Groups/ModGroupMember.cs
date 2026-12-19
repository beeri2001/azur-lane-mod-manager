namespace AzurLaneModManager.Mods.Groups;

/// <summary>
/// One mod in a <see cref="ModGroup"/>.
/// A mod is in a group at most once, and can be in several groups.
/// </summary>
public class ModGroupMember
{
    public Guid GroupId { get; set; }

    public Guid ModId { get; set; }

    /// <summary>
    /// When the mod was added to the group (UTC).
    /// For display and ordering only, never compared across devices.
    /// </summary>
    public DateTime AddedAt { get; set; }
}
