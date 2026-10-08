namespace AzurLaneModManager.Importing.Models.Planning;

/// <summary>
/// What the planner found in a directory: the proposed mods, and an issue for everything that is not part of one. Both
/// lists are in a fixed (ordinal) order, so a plan is the same on every system.
/// </summary>
public sealed class ImportPlan
{
    /// <summary>
    /// Ordered by <see cref="ProposedMod.SourcePath"/>, then by name.
    /// </summary>
    public IReadOnlyList<ProposedMod> Mods { get; }

    /// <summary>
    /// Ordered by <see cref="ImportIssue.Path"/>.
    /// </summary>
    public IReadOnlyList<ImportIssue> Issues { get; }

    public ImportPlan(IReadOnlyList<ProposedMod> mods, IReadOnlyList<ImportIssue> issues)
    {
        Mods = mods;
        Issues = issues;
    }
}
