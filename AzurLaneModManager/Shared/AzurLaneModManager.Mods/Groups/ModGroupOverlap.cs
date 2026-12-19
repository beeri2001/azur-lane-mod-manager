namespace AzurLaneModManager.Mods.Groups;

/// <summary>
/// The mods in one group that change the same game files as a mod being edited, and so would have to leave the group.
/// The Api names them when it refuses the edit, and gets the same back once the user agrees that they leave.
/// </summary>
public class ModGroupOverlap
{
    public Guid GroupId { get; set; }

    public List<Guid> ModIds { get; set; } = [];

    /// <summary>
    /// Whether every mod of this overlap is in <paramref name="agreedOverlaps"/>, for the same group.
    /// </summary>
    public bool IsCoveredBy(IReadOnlyList<ModGroupOverlap> agreedOverlaps)
    {
        IEnumerable<Guid> agreedModIds =
            from agreedOverlap in agreedOverlaps
            where agreedOverlap.GroupId == GroupId
            from modId in agreedOverlap.ModIds
            select modId;

        return !ModIds.Except(agreedModIds).Any();
    }
}
