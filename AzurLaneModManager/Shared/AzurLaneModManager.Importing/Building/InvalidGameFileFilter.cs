using AzurLaneModManager.Bundles.Identity;
using AzurLaneModManager.Importing.Models.Planning;
using AzurLaneModManager.Importing.Models.Scanning;
using AzurLaneModManager.Importing.Rules;

namespace AzurLaneModManager.Importing.Building;

/// <summary>
/// Leaves out of the proposed mods, once the recognizers are done, the files that cannot be one of a mod's game files.
/// Each file already went where its bundle says (<see cref="ProposedFile.Factory.FromScannedFile"/>); a file that is not a
/// bundle, a damaged one, one that could not be opened, a second file naming the same game path, or one no type of mod
/// claims is left out of its mod with an issue of its own, and the mod waits for the user's approval. A mod left without
/// files is not proposed.
/// </summary>
internal sealed class InvalidGameFileFilter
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

    internal InvalidGameFileFilter(UnityBundleIdentityReader bundleReader)
    {
        _bundleReader = bundleReader;
    }

    /// <summary>
    /// Leaves out of the mods in <paramref name="plan"/> the files that cannot be among their game files.
    /// </summary>
    /// <exception cref="OperationCanceledException"><paramref name="cancellationToken"/> was cancelled.</exception>
    internal void Filter(ImportPlanBuilder plan, CancellationToken cancellationToken)
    {
        foreach (ProposedMod mod in plan.Mods.ToList())
            FilterFiles(mod, plan, cancellationToken);
    }

    /// <exception cref="OperationCanceledException"><paramref name="cancellationToken"/> was cancelled.</exception>
    private void FilterFiles(ProposedMod mod, ImportPlanBuilder plan, CancellationToken cancellationToken)
    {
        // Of two files naming one game path, the one named for it stays (the other is often another version, named "1"),
        // and of two named alike, the one first by its path.
        List<ProposedFile> filesBySource = mod.Files.ToList();
        filesBySource.Sort(CompareFiles);

        List<ProposedFile> gameFiles = [];
        List<string> leftOutFilePaths = [];
        HashSet<string> targetPaths = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        foreach (ProposedFile file in filesBySource)
        {
            cancellationToken.ThrowIfCancellationRequested();
            ProposedFile? gameFile = file.GameDirectory is null ? ReadUnreadFile(file, plan) : file;

            if (gameFile is null)
            {
                leftOutFilePaths.Add(file.SourcePath);
            }
            else if (!targetPaths.Add(gameFile.TargetPath!))
            {
                plan.AddIssue(file.SourcePath, ImportIssueReason.SameGamePath, $"{gameFile.GameDirectory}/{gameFile.FileName}");
                leftOutFilePaths.Add(file.SourcePath);
            }
            else if (ModCategoryRules.GetCategory(gameFile) is null)
            {
                plan.AddIssue(file.SourcePath, ImportIssueReason.UnsupportedKind, $"{gameFile.GameDirectory}/{gameFile.FileName}");
                leftOutFilePaths.Add(file.SourcePath);
            }
            else
            {
                gameFiles.Add(gameFile);
            }
        }

        if (gameFiles.Count == 0)
            plan.RemoveMod(mod);
        else
            mod.PlaceFiles(ImportPlanBuilder.SortFiles(gameFiles), leftOutFilePaths);

        static int CompareFiles(ProposedFile first, ProposedFile second)
        {
            int byName = first.IsNamedOtherwise.CompareTo(second.IsNamedOtherwise);
            return byName != 0 ? byName : string.CompareOrdinal(ImportPlanBuilder.GetSortKey(first.SourcePath), ImportPlanBuilder.GetSortKey(second.SourcePath));
        }
    }

    // A file without a game directory is one the scan did not read as a usable bundle; reading it now says why, or, for a
    // listed file of a mod in the suite's own format that the scan did not take for a bundle, where it goes after all.
    // Null, with an issue in the plan, when it cannot be one of the game files.
    private ProposedFile? ReadUnreadFile(ProposedFile file, ImportPlanBuilder plan)
    {
        UnityBundleReading reading = _bundleReader.Read(file.SourcePath);
        ScannedFile scannedFile = new ScannedFile(file.SourcePath, Path.GetFileName(file.SourcePath), FileKind.Bundle, 0, reading);
        if (scannedFile.IsUsableBundle)
            return ProposedFile.Factory.FromScannedFile(scannedFile, null, file.IsChangedSinceExport);

        plan.AddIssue(file.SourcePath, ReasonsByRead[reading.Result]);
        return null;
    }
}
