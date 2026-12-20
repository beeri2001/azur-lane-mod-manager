using AzurLaneModManager.Mods;

namespace AzurLaneModManager.ModGroups;

/// <summary>
/// How a change of a group ended, and the mods that were in the way.
/// </summary>
public sealed class ModGroupChangeResult
{
    public ModGroupChangeOutcome Outcome { get; }

    /// <summary>
    /// The mods in the group that change the same game files as an added one, and leave the group if the user agrees.
    /// Only filled for <see cref="ModGroupChangeOutcome.Overlaps"/>.
    /// </summary>
    public IReadOnlyList<Mod> OverlappingMembers { get; }

    /// <summary>
    /// The mods to add that change the same game files as each other: they cannot be added together, whatever the user agrees to.
    /// Only filled for <see cref="ModGroupChangeOutcome.Overlaps"/>.
    /// </summary>
    public IReadOnlyList<Mod> ClashingMods { get; }

    public ModGroupChangeResult(ModGroupChangeOutcome outcome)
    {
        Outcome = outcome;

        OverlappingMembers = [];
        ClashingMods = [];
    }

    public ModGroupChangeResult(ModGroupChangeOutcome outcome, IReadOnlyList<Mod> overlappingMembers, IReadOnlyList<Mod> clashingMods)
    {
        Outcome = outcome;
        OverlappingMembers = overlappingMembers;
        ClashingMods = clashingMods;
    }
}
