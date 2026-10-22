using AzurLaneModManager.Bundles;
using AzurLaneModManager.Importing.Models.Planning;
using AzurLaneModManager.Importing.Models.Scanning;

namespace AzurLaneModManager.Importing.Building;

/// <summary>
/// Settles the files of the proposed mods once the recognizers are done. Each file already went where its bundle says
/// (<see cref="ProposedFile.Factory.FromScannedFile"/>); a file that cannot be one of the mod's game files (not a bundle,
/// a damaged one, one that could not be opened, or one naming the same game path as another file of the mod) is left
/// out of its mod with an issue of its own, and the mod waits for the user's approval. A mod left without files is not
/// proposed.
/// </summary>
internal sealed class BundlePlacer
{
    private static readonly IReadOnlyDictionary<UnityBundleRead, ImportIssueReason> ReasonsByRead = new Dictionary<UnityBundleRead, ImportIssueReason>
    {
        [UnityBundleRead.NotBundle] = ImportIssueReason.NotUnityBundle,
        [UnityBundleRead.Unreadable] = ImportIssueReason.UnreadableFile,
        [UnityBundleRead.Damaged] = ImportIssueReason.DamagedBundle,
        // Read, but naming no game path.
        [UnityBundleRead.Read] = ImportIssueReason.DamagedBundle
    };

    private readonly UnityBundleIdentityReader _bundleReader;

    internal BundlePlacer(UnityBundleIdentityReader bundleReader)
    {
        _bundleReader = bundleReader;
    }

    /// <summary>
    /// Leaves out of the mods in <paramref name="plan"/> the files that cannot be among their game files.
    /// </summary>
    /// <exception cref="OperationCanceledException"><paramref name="cancellationToken"/> was cancelled.</exception>
    internal void Place(ImportPlanBuilder plan, CancellationToken cancellationToken)
    {
        List<ProposedMod> mods = plan.Mods.ToList();

        foreach (ProposedMod mod in mods)
            PlaceFiles(mod, plan, cancellationToken);

        ReportPreviewsWithoutMod(mods, plan);
    }

    /// <exception cref="OperationCanceledException"><paramref name="cancellationToken"/> was cancelled.</exception>
    private void PlaceFiles(ProposedMod mod, ImportPlanBuilder plan, CancellationToken cancellationToken)
    {
        // Of two files naming one game path, the one first by its path stays.
        List<ProposedFile> filesBySource = mod.Files.ToList();
        filesBySource.Sort((first, second) => string.CompareOrdinal(ImportPlanBuilder.GetSortKey(first.SourcePath), ImportPlanBuilder.GetSortKey(second.SourcePath)));

        List<ProposedFile> placedFiles = [];
        List<string> leftOutFilePaths = [];
        HashSet<string> targetPaths = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        foreach (ProposedFile file in filesBySource)
        {
            cancellationToken.ThrowIfCancellationRequested();
            ProposedFile? placedFile = file.GameDirectory is null ? PlaceUnreadFile(file, plan) : file;

            if (placedFile is null)
            {
                leftOutFilePaths.Add(file.SourcePath);
            }
            else if (!targetPaths.Add(placedFile.TargetPath!))
            {
                plan.AddIssue(file.SourcePath, ImportIssueReason.SameGamePath, $"{placedFile.GameDirectory}/{placedFile.FileName}");
                leftOutFilePaths.Add(file.SourcePath);
            }
            else
            {
                placedFiles.Add(placedFile);
            }
        }

        if (placedFiles.Count == 0)
            plan.RemoveMod(mod);
        else
            mod.PlaceFiles(ImportPlanBuilder.SortFiles(placedFiles), leftOutFilePaths);
    }

    // The preview of a mod that is not proposed is accounted for by an issue of its own, unless a proposed mod shares it
    // (variants can).
    private static void ReportPreviewsWithoutMod(IReadOnlyList<ProposedMod> foundMods, ImportPlanBuilder plan)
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

    // A file without a game directory is one the scan did not read as a usable bundle; reading it now says why, or, for a
    // listed file of a mod in the suite's own format that the scan did not take for a bundle, where it goes after all.
    // Null, with an issue in the plan, when it cannot be one of the game files.
    private ProposedFile? PlaceUnreadFile(ProposedFile file, ImportPlanBuilder plan)
    {
        UnityBundleReading reading = _bundleReader.Read(file.SourcePath);
        ScannedFile scannedFile = new ScannedFile(file.SourcePath, Path.GetFileName(file.SourcePath), FileKind.Bundle, 0, reading);
        if (scannedFile.IsUsableBundle)
            return ProposedFile.Factory.FromScannedFile(scannedFile, null, file.IsChangedSinceExport);

        plan.AddIssue(file.SourcePath, ReasonsByRead[reading.Result]);
        return null;
    }
}
