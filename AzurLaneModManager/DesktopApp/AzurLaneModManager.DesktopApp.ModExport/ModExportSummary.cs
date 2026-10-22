namespace AzurLaneModManager.DesktopApp.ModExport;

/// <summary>
/// How an export ended: whether it ran, the directory it wrote (or would have), and how each mod's export ended.
/// </summary>
public sealed class ModExportSummary
{
    public ModExportStatus Status { get; }

    /// <summary>
    /// The export's directory: the mod's own directory for one mod, the mod pack's for several.
    /// </summary>
    public string Directory { get; }

    /// <summary>
    /// Each mod's result, in the order the mods were given; empty when the export did not start.
    /// </summary>
    public IReadOnlyList<ModExportResult> Results { get; }

    public ModExportSummary(ModExportStatus status, string directory, IReadOnlyList<ModExportResult> results)
    {
        Status = status;
        Directory = directory;
        Results = results;
    }
}
