using AzurLaneModManager.Core.Mods;
using AzurLaneModManager.Importing.Models.Planning;

namespace AzurLaneModManager.Api.PrototypingApp.Importing;

/// <summary>
/// What the import did with one proposed mod.
/// </summary>
public sealed class ModImportResult
{
    public ProposedMod ProposedMod { get; }

    public ModImportOutcome Outcome { get; }

    /// <summary>
    /// The mod as it is now in the catalog; set only when the outcome is <see cref="ModImportOutcome.Imported"/>.
    /// </summary>
    public Mod? Mod { get; }

    /// <summary>
    /// Why storing the mod failed; set only when the outcome is <see cref="ModImportOutcome.Failed"/>.
    /// </summary>
    public Exception? Failure { get; }

    public ModImportResult(ProposedMod proposedMod, ModImportOutcome outcome, Mod? mod, Exception? failure)
    {
        ProposedMod = proposedMod;
        Outcome = outcome;
        Mod = mod;
        Failure = failure;
    }
}
