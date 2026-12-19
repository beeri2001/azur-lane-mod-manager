using AzurLaneModManager.Mods;
using AzurLaneModManager.Mods.Groups;

namespace AzurLaneModManager.DesktopApp.ModEditing.Results;

/// <summary>
/// How saving an edit of a mod ended, with the mod as the catalog has it now when it was saved.
/// </summary>
public sealed class ModEditResult
{
    public ModEditOutcome Outcome { get; }

    /// <summary>
    /// The edited mod, with its new revision, or the new mod when the edit was saved as one; null unless <see cref="Outcome"/> is <see cref="ModEditOutcome.Saved"/>.
    /// </summary>
    public Mod? EditedMod { get; }

    /// <summary>
    /// The mods that would have to leave each group; only filled for <see cref="ModEditOutcome.OverlapsInGroup"/>.
    /// </summary>
    public IReadOnlyList<ModGroupOverlap> GroupOverlaps { get; }

    public ModEditResult(ModEditOutcome outcome, Mod? editedMod)
    {
        Outcome = outcome;
        EditedMod = editedMod;

        GroupOverlaps = [];
    }

    public ModEditResult(IReadOnlyList<ModGroupOverlap> groupOverlaps)
    {
        GroupOverlaps = groupOverlaps;

        Outcome = ModEditOutcome.OverlapsInGroup;
    }
}
