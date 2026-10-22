using AzurLaneModManager.AzurLaneFiles;
using AzurLaneModManager.Importing.Building;
using AzurLaneModManager.Importing.Models.Planning;
using AzurLaneModManager.Importing.Models.Scanning;
using AzurLaneModManager.Mods;

namespace AzurLaneModManager.Importing.Recognizers;

/// <summary>
/// A mod directory in the suite's own format, as the desktop app exports a mod: a directory with a metadata file
/// (<see cref="ModMetadataFile"/>). The mod is what the file says, and the importer looks for nothing else in the
/// directory: every other file there is left out (<see cref="ImportIssueReason.NotInMetadataFile"/>). A metadata file
/// that cannot be read or lists the files wrongly makes the directory an invalid mod. What changed since the export is
/// a reason for a manual review: a listed file that is missing is left out, one that changed is taken as it is now, a
/// missing preview leaves the mod without one, and a placement outside its limits is left for the middle.
/// </summary>
internal sealed class MetadataFileRecognizer
{
    // What makes the metadata file itself wrong, so nothing is taken from it.
    private static readonly IReadOnlySet<ModMetadataFileProblem> BrokenFileProblems = new HashSet<ModMetadataFileProblem>
    {
        ModMetadataFileProblem.NoFiles,
        ModMetadataFileProblem.PathInvalid,
        ModMetadataFileProblem.PathListedTwice,
        ModMetadataFileProblem.PreviewNameInvalid
    };

    private static readonly IReadOnlyDictionary<ModMetadataFileProblem, ManualReviewReason> ReviewReasonsByProblem = new Dictionary<ModMetadataFileProblem, ManualReviewReason>
    {
        [ModMetadataFileProblem.FileMissing] = ManualReviewReason.ListedFileMissing,
        [ModMetadataFileProblem.FileUnreadable] = ManualReviewReason.ListedFileMissing,
        [ModMetadataFileProblem.FileSizeWrong] = ManualReviewReason.ListedFileChanged,
        [ModMetadataFileProblem.FileHashWrong] = ManualReviewReason.ListedFileChanged,
        [ModMetadataFileProblem.PreviewMissing] = ManualReviewReason.PreviewMissing,
        [ModMetadataFileProblem.PlacementOutOfLimits] = ManualReviewReason.PlacementOutOfLimits
    };

    private readonly ModMetadataFileReader _metadataFileReader;

    internal MetadataFileRecognizer(ModMetadataFileReader metadataFileReader)
    {
        _metadataFileReader = metadataFileReader;
    }

    /// <summary>
    /// Whether <paramref name="directory"/> holds a metadata file; when it does, the whole directory is planned here, as a
    /// proposed mod or as an invalid one. Every listed file is read in full for its hash.
    /// </summary>
    /// <exception cref="OperationCanceledException"><paramref name="cancellationToken"/> was cancelled.</exception>
    internal bool TryRecognize(ScannedDirectory directory, ImportPlanBuilder plan, CancellationToken cancellationToken)
    {
        ScannedFile? metadataFile = directory.Files.FirstOrDefault(file => string.Equals(file.Name, ModMetadataFile.FileName, StringComparison.OrdinalIgnoreCase));
        if (metadataFile is null)
            return false;

        ModMetadataFileReading reading = _metadataFileReader.Read(directory.Path, cancellationToken);
        if (reading.File is not ModMetadataFile file)
        {
            bool isVersionUnknown = reading.Issues.Any(issue => issue.Problem == ModMetadataFileProblem.VersionUnknown);
            plan.AddIssue(directory.Path, isVersionUnknown ? ImportIssueReason.MetadataFileVersionUnknown : ImportIssueReason.MetadataFileUnreadable);
            return true;
        }

        ModMetadataFileIssue? brokenIssue = reading.Issues.FirstOrDefault(issue => BrokenFileProblems.Contains(issue.Problem));
        if (brokenIssue is not null)
        {
            plan.AddIssue(directory.Path, ImportIssueReason.MetadataFileInvalid, brokenIssue.Path);
            return true;
        }

        ProposeMod(directory, metadataFile, file, reading.Issues, plan);
        return true;
    }

    private static void ProposeMod(ScannedDirectory directory, ScannedFile metadataFile, ModMetadataFile file, IReadOnlyList<ModMetadataFileIssue> issues, ImportPlanBuilder plan)
    {
        IEnumerable<string?> leftOutPathQuery =
            from issue in issues
            where issue.Problem is ModMetadataFileProblem.FileMissing or ModMetadataFileProblem.FileUnreadable
            select issue.Path;

        HashSet<string?> leftOutPaths = new HashSet<string?>(leftOutPathQuery, StringComparer.OrdinalIgnoreCase);

        IEnumerable<string?> changedPathQuery =
            from issue in issues
            where issue.Problem is ModMetadataFileProblem.FileSizeWrong or ModMetadataFileProblem.FileHashWrong
            select issue.Path;

        HashSet<string?> changedPaths = new HashSet<string?>(changedPathQuery, StringComparer.OrdinalIgnoreCase);

        IEnumerable<ProposedFile> fileQuery =
            from entry in file.Files
            where !leftOutPaths.Contains(entry.TargetPath)
            select CreateFile(directory.Path, entry.TargetPath, changedPaths.Contains(entry.TargetPath));

        IEnumerable<string> missingPathQuery =
            from entry in file.Files
            where leftOutPaths.Contains(entry.TargetPath)
            select entry.TargetPath;

        List<string> missingPaths = missingPathQuery.ToList();

        List<ProposedFile> files = ImportPlanBuilder.SortFiles(fileQuery);
        if (files.Count == 0)
        {
            plan.AddIssue(directory.Path, ImportIssueReason.MetadataFileFilesMissing);
            return;
        }

        bool isPreviewMissing = issues.Any(issue => issue.Problem == ModMetadataFileProblem.PreviewMissing);
        string? previewPath = file.Preview is null || isPreviewMissing ? null : Path.Combine(directory.Path, file.Preview);

        // Each reason once, in the order of their values, as a proposal keeps them.
        IEnumerable<ManualReviewReason> reasonQuery =
            from issue in issues
            select ReviewReasonsByProblem[issue.Problem];

        SortedSet<ManualReviewReason> reasons = new SortedSet<ManualReviewReason>(reasonQuery);
        if (files.Any(proposedFile => proposedFile.GameDirectory is null))
            reasons.Add(ManualReviewReason.GameDirectoryUnknown);

        plan.AddMod(ProposedMod.Factory.CreateFromMetadataFile(file, files, previewPath, directory.Path, [.. reasons], missingPaths));
        ReportUnlistedFiles(directory, metadataFile, files, previewPath, plan);
    }

    // The listed game path's file at its place in the mod's directory ("AssetBundles/painting/x" is "painting/x"). Its
    // game directory is known only when it is one of the game's, as in any other layout; otherwise the review asks for
    // it (a file right in AssetBundles, or in a directory the game does not have).
    private static ProposedFile CreateFile(string modDirectory, string targetPath, bool isChangedSinceExport)
    {
        string relativePath = ModDirectoryLayout.GetRelativeFilePath(targetPath);
        string sourcePath = Path.GetFullPath(Path.Combine(modDirectory, relativePath));
        int separatorIndex = relativePath.LastIndexOf('/');
        string fileName = relativePath[(separatorIndex + 1)..];
        string? gameDirectory = separatorIndex < 0 ? null : KnownGameDirectories.FindExactMatch(relativePath[..separatorIndex]);

        return new ProposedFile(sourcePath, fileName, gameDirectory, isChangedSinceExport);
    }

    // Everything in the directory, at any depth, that is neither the metadata file, nor a file of the mod, nor its preview.
    private static void ReportUnlistedFiles(ScannedDirectory directory, ScannedFile metadataFile, IReadOnlyList<ProposedFile> files, string? previewPath, ImportPlanBuilder plan)
    {
        HashSet<string> usedPaths = new HashSet<string>(StringComparer.OrdinalIgnoreCase) { Path.GetFullPath(metadataFile.Path) };
        foreach (ProposedFile file in files)
            usedPaths.Add(file.SourcePath);

        if (previewPath is not null)
            usedPaths.Add(Path.GetFullPath(previewPath));

        ReportUnlistedFiles(directory, usedPaths, plan);
    }

    private static void ReportUnlistedFiles(ScannedDirectory directory, HashSet<string> usedPaths, ImportPlanBuilder plan)
    {
        foreach (ScannedFile file in directory.Files)
        {
            if (!usedPaths.Contains(Path.GetFullPath(file.Path)))
                plan.AddIssue(file.Path, ImportIssueReason.NotInMetadataFile);
        }

        foreach (ScannedDirectory subdirectory in directory.Directories)
            ReportUnlistedFiles(subdirectory, usedPaths, plan);
    }
}
