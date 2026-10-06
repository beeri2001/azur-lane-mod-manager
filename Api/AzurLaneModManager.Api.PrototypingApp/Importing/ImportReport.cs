namespace AzurLaneModManager.Api.PrototypingApp.Importing;

/// <summary>
/// What an import did with the mods of a plan, one result per proposed mod, in the plan's order.
/// </summary>
public sealed class ImportReport
{
    public IReadOnlyList<ModImportResult> Results { get; }

    public ImportReport(IReadOnlyList<ModImportResult> results)
    {
        Results = results;
    }

    /// <summary>
    /// How many mods ended with this <paramref name="outcome"/>.
    /// </summary>
    public int Count(ModImportOutcome outcome) =>
        Results.Count(result => result.Outcome == outcome);
}
