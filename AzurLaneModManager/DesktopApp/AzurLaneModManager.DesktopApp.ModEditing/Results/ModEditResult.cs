using AzurLaneModManager.Mods;

namespace AzurLaneModManager.DesktopApp.ModEditing.Results;

/// <summary>
/// How saving an edit of a mod ended, with the mod as the catalog has it now when it was saved.
/// </summary>
public sealed class ModEditResult
{
    public ModEditOutcome Outcome { get; }

    /// <summary>
    /// The edited mod, with its new revision, or the new mod when the edit was saved as one; null unless
    /// <see cref="Outcome"/> is <see cref="ModEditOutcome.Saved"/>.
    /// </summary>
    public Mod? EditedMod { get; }

    public ModEditResult(ModEditOutcome outcome, Mod? editedMod)
    {
        Outcome = outcome;
        EditedMod = editedMod;
    }
}
