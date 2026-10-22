using AzurLaneModManager.Mods;

namespace AzurLaneModManager.DesktopApp.ModExport;

/// <summary>
/// How the export of one mod ended.
/// </summary>
public sealed class ModExportResult
{
    public Mod Mod { get; }

    public ModExportOutcome Outcome { get; }

    public ModExportResult(Mod mod, ModExportOutcome outcome)
    {
        Mod = mod;
        Outcome = outcome;
    }
}
