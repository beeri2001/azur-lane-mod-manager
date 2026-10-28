using AzurLaneModManager.Importing.Models.Planning;
using AzurLaneModManager.Importing.Models.Scanning;

namespace AzurLaneModManager.Importing.Building;

/// <summary>
/// Collects the proposed mods and the issues while the planner goes through a directory, and turns them into the
/// <see cref="ImportPlan"/> once everything is known.
/// </summary>
internal sealed class ImportPlanBuilder
{
    private readonly List<ProposedMod> _mods = [];
    private readonly List<ImportIssue> _issues = [];

    /// <summary>
    /// The mods proposed so far, in the order they were found.
    /// </summary>
    internal IReadOnlyList<ProposedMod> Mods => _mods;

    internal void AddMod(ProposedMod mod) =>
        _mods.Add(mod);

    internal void RemoveMod(ProposedMod mod) =>
        _mods.Remove(mod);

    internal void AddIssue(string path, ImportIssueReason reason, string? detail = null) =>
        _issues.Add(new ImportIssue(path, IssueLookups.KindsByReason[reason], reason, detail));

    /// <summary>
    /// An issue for a file that is not a bundle, with the reason its kind gives.
    /// </summary>
    internal void AddFileIssue(ScannedFile file, bool isInGameDirectory)
    {
        Dictionary<FileKind, ImportIssueReason> reasons = isInGameDirectory ? IssueLookups.ReasonsByFileKindInGameDirectory : IssueLookups.ReasonsByFileKind;
        AddIssue(file.Path, reasons[file.Kind]);
    }

    /// <summary>
    /// The finished plan. Loose bundles that would share a name get their directory's name added; any other name that is
    /// still not unique is marked for a manual review. Mods and issues are put in their fixed (ordinal) order.
    /// </summary>
    internal ImportPlan Build()
    {
        AddDirectoryNamesToClashingLooseBundles();
        MarkNamesThatAreNotUnique();

        _mods.Sort(CompareMods);
        _issues.Sort(CompareIssues);

        return new ImportPlan(_mods.ToList(), _issues.ToList());

        static int CompareMods(ProposedMod first, ProposedMod second)
        {
            int bySource = string.CompareOrdinal(GetSortKey(first.SourcePath), GetSortKey(second.SourcePath));

            return bySource != 0 ? bySource : string.CompareOrdinal(first.ModDraft.Name, second.ModDraft.Name);
        }

        static int CompareIssues(ImportIssue first, ImportIssue second) =>
            string.CompareOrdinal(GetSortKey(first.Path), GetSortKey(second.Path));
    }

    /// <summary>
    /// Files in their fixed order: by target path (unknown ones first), then by source path.
    /// </summary>
    internal static List<ProposedFile> SortFiles(IEnumerable<ProposedFile> files)
    {
        List<ProposedFile> sortedFiles = files.ToList();
        sortedFiles.Sort(CompareFiles);
        return sortedFiles;

        static int CompareFiles(ProposedFile first, ProposedFile second)
        {
            int byTarget = string.CompareOrdinal(first.TargetPath, second.TargetPath);

            return byTarget != 0 ? byTarget : string.CompareOrdinal(GetSortKey(first.SourcePath), GetSortKey(second.SourcePath));
        }
    }

    /// <summary>
    /// The path with / as the separator, so paths compared by it are in the same order on every system.
    /// </summary>
    internal static string GetSortKey(string path) =>
        path.Replace(Path.DirectorySeparatorChar, '/');

    private void AddDirectoryNamesToClashingLooseBundles()
    {
        IEnumerable<ProposedMod> query =
            from mod in _mods
            group mod by mod.ModDraft.Name into sameName
            where sameName.Count() > 1
            from mod in sameName
            where mod.Layout == ModLayout.LooseBundle
            select mod;

        List<ProposedMod> clashingLooseBundles = query.ToList();

        foreach (ProposedMod looseBundle in clashingLooseBundles)
            looseBundle.ModDraft.Name = $"{looseBundle.ModDraft.Name} ({Path.GetFileName(looseBundle.SourcePath)})";
    }

    private void MarkNamesThatAreNotUnique()
    {
        IEnumerable<ProposedMod> query =
            from mod in _mods
            group mod by mod.ModDraft.Name into sameName
            where sameName.Count() > 1
            from mod in sameName
            where mod.Layout != ModLayout.LooseBundle
            select mod;

        List<ProposedMod> modsWithSharedNames = query.ToList();

        foreach (ProposedMod mod in modsWithSharedNames)
            mod.AddManualReviewReason(ManualReviewReason.NameNotUnique);
    }

    /// <summary>
    /// Which kind each issue reason is, and which reason a file that is not a bundle gets.
    /// </summary>
    private static class IssueLookups
    {
        internal static readonly Dictionary<ImportIssueReason, ImportIssueKind> KindsByReason = new Dictionary<ImportIssueReason, ImportIssueKind>
        {
            [ImportIssueReason.Note] = ImportIssueKind.Ignored,
            [ImportIssueReason.Archive] = ImportIssueKind.NotRecognized,
            [ImportIssueReason.UnknownFileKind] = ImportIssueKind.NotRecognized,
            [ImportIssueReason.NonPrimaryPreview] = ImportIssueKind.Ignored,
            [ImportIssueReason.ImageInGameDirectory] = ImportIssueKind.Ignored,
            [ImportIssueReason.EmptyDirectory] = ImportIssueKind.Ignored,
            [ImportIssueReason.NoBundles] = ImportIssueKind.NotRecognized,
            [ImportIssueReason.UnknownGameDirectory] = ImportIssueKind.Invalid,
            [ImportIssueReason.DirectoryInGameDirectory] = ImportIssueKind.Invalid,
            [ImportIssueReason.NotInMetadataFile] = ImportIssueKind.NotRecognized,
            [ImportIssueReason.UnusedInMetadataFile] = ImportIssueKind.Ignored,
            [ImportIssueReason.MetadataFileUnreadable] = ImportIssueKind.Invalid,
            [ImportIssueReason.MetadataFileVersionUnknown] = ImportIssueKind.Invalid,
            [ImportIssueReason.MetadataFileInvalid] = ImportIssueKind.Invalid,
            [ImportIssueReason.MetadataFileFilesMissing] = ImportIssueKind.Invalid,
            [ImportIssueReason.NotUnityBundle] = ImportIssueKind.NotRecognized,
            [ImportIssueReason.DamagedBundle] = ImportIssueKind.NotRecognized,
            [ImportIssueReason.UnreadableFile] = ImportIssueKind.NotRecognized,
            [ImportIssueReason.SameGamePath] = ImportIssueKind.NotRecognized,
            [ImportIssueReason.PreviewWithoutMod] = ImportIssueKind.Ignored,
            [ImportIssueReason.UnsupportedKind] = ImportIssueKind.NotRecognized
        };

        // A file that is not a bundle, outside a game directory.
        internal static readonly Dictionary<FileKind, ImportIssueReason> ReasonsByFileKind = new Dictionary<FileKind, ImportIssueReason>
        {
            [FileKind.Image] = ImportIssueReason.NonPrimaryPreview,
            [FileKind.Note] = ImportIssueReason.Note,
            [FileKind.Archive] = ImportIssueReason.Archive,
            [FileKind.Other] = ImportIssueReason.UnknownFileKind
        };

        // A file that is not a bundle, inside a game directory.
        internal static readonly Dictionary<FileKind, ImportIssueReason> ReasonsByFileKindInGameDirectory = new Dictionary<FileKind, ImportIssueReason>
        {
            [FileKind.Image] = ImportIssueReason.ImageInGameDirectory,
            [FileKind.Note] = ImportIssueReason.Note,
            [FileKind.Archive] = ImportIssueReason.Archive,
            [FileKind.Other] = ImportIssueReason.UnknownFileKind
        };
    }
}
