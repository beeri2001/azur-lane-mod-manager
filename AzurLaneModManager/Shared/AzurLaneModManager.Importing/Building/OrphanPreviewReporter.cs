using AzurLaneModManager.Importing.Models.Planning;

namespace AzurLaneModManager.Importing.Building;

/// <summary>
/// Reports the previews of mods the recognizers found but the plan no longer proposes (every file was left out), so each
/// such preview is accounted for by an issue of its own, unless a proposed mod shares it (variants can).
/// </summary>
internal sealed class OrphanPreviewReporter
{
    /// <summary>
    /// Adds an issue to <paramref name="plan"/> for each preview of the <paramref name="foundMods"/> that no mod it still
    /// proposes uses.
    /// </summary>
    internal void Report(IReadOnlyList<ProposedMod> foundMods, ImportPlanBuilder plan)
    {
        HashSet<string> usedPreviewPaths = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (ProposedMod mod in plan.Mods)
        {
            if (mod.PreviewImagePath is not null)
                usedPreviewPaths.Add(mod.PreviewImagePath);
        }

        IEnumerable<string> query =
            from mod in foundMods
            where mod.PreviewImagePath is not null
            where !usedPreviewPaths.Contains(mod.PreviewImagePath!)
            select mod.PreviewImagePath!;

        List<string> previewPaths = query.Distinct(StringComparer.OrdinalIgnoreCase).ToList();

        foreach (string previewPath in previewPaths)
            plan.AddIssue(previewPath, ImportIssueReason.PreviewWithoutMod);
    }
}
