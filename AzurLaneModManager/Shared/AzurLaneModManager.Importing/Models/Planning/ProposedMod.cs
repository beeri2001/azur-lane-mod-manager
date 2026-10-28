using AzurLaneModManager.Importing.Building;
using AzurLaneModManager.Importing.Rules;
using AzurLaneModManager.Mods;

namespace AzurLaneModManager.Importing.Models.Planning;

/// <summary>
/// A mod the planner found, ready to be reviewed and uploaded.
/// </summary>
public sealed class ProposedMod
{
    private readonly List<ProposedFile> _files;
    private readonly List<ManualReviewReason> _manualReviewReasons;
    private readonly List<string> _missingFilePaths;
    private readonly List<string> _leftOutFilePaths;
    private readonly List<string> _unusedFilePaths;

    /// <summary>
    /// Identifies the proposal where it is kept (the desktop app keeps the proposals of failed uploads); not the id the mod
    /// gets on the mod server.
    /// </summary>
    public Guid Id { get; }

    /// <summary>
    /// What is sent to start the mod's draft. <see cref="ModDraftStart.FilePaths"/> holds the target paths of the files
    /// whose game directory is known. <see cref="ModDraftStart.Description"/>, <see cref="ModDraftStart.Source"/> and
    /// <see cref="ModDraftStart.Authors"/> stay empty, and the preview is placed in the middle, except for a mod in the
    /// suite's own format (<see cref="ModLayout.MetadataFile"/>), which takes them from its metadata file.
    /// </summary>
    public ModDraftStart ModDraft { get; }

    /// <summary>
    /// Every bundle of the mod, ordered by target path, then by source path.
    /// </summary>
    public IReadOnlyList<ProposedFile> Files => _files;

    public string? PreviewImagePath { get; private set; }

    /// <summary>
    /// Whether the preview was created from the mod's bundles (<see cref="UseCreatedPreview"/>) rather than found with the
    /// mod.
    /// </summary>
    public bool IsPreviewCreated { get; private set; }

    /// <summary>
    /// The directory the mod was found in; for a loose bundle, the directory that holds it. Several mods can share it (the
    /// skins of a dump, loose bundles side by side); where each file comes from is in <see cref="Files"/>.
    /// </summary>
    public string SourcePath { get; }

    public ModLayout Layout { get; }

    /// <summary>
    /// Why the mod needs a manual review before it is uploaded; empty when nothing does.
    /// </summary>
    public IReadOnlyList<ManualReviewReason> ManualReviewReasons => _manualReviewReasons;

    /// <summary>
    /// The game paths its metadata file lists that are missing or cannot be read (a mod in the suite's own format,
    /// <see cref="ManualReviewReason.ListedFileMissing"/>), in the file's order; the mod is proposed without them. Empty for any
    /// other mod.
    /// </summary>
    public IReadOnlyList<string> MissingFilePaths => _missingFilePaths;

    /// <summary>
    /// The paths on disk of the mod's files that cannot be one of its game files (<see cref="ManualReviewReason.FilesLeftOut"/>):
    /// not a bundle, a damaged one, one that could not be opened, or one naming the same game path as another file of the
    /// mod. Each has an issue of its own in the plan; the mod is proposed without them.
    /// </summary>
    public IReadOnlyList<string> LeftOutFilePaths => _leftOutFilePaths;

    /// <summary>
    /// The files in the mod's own directory that it does not install, which are kept with it as its unused files: their
    /// paths inside <see cref="SourcePath"/>, separated by "/", in ordinal order. The draft announces them
    /// (<see cref="ModDraftStart.UnusedFilePaths"/>) unless the user leaves them out. Empty for a mod that has no
    /// directory of its own (a loose bundle, the skins of a dump).
    /// </summary>
    public IReadOnlyList<string> UnusedFilePaths => _unusedFilePaths;

    public ProposedMod(
        ModDraftStart modDraft,
        IReadOnlyList<ProposedFile> files,
        string? previewImagePath,
        string sourcePath,
        ModLayout layout,
        IReadOnlyList<ManualReviewReason> manualReviewReasons,
        IReadOnlyList<string>? missingFilePaths = null,
        IReadOnlyList<string>? leftOutFilePaths = null,
        IReadOnlyList<string>? unusedFilePaths = null)
    {
        ModDraft = modDraft;
        PreviewImagePath = previewImagePath;
        SourcePath = sourcePath;
        Layout = layout;

        Id = Guid.NewGuid();
        _files = files.ToList();
        _manualReviewReasons = manualReviewReasons.ToList();
        _missingFilePaths = missingFilePaths?.ToList() ?? [];
        _leftOutFilePaths = leftOutFilePaths?.ToList() ?? [];
        _unusedFilePaths = unusedFilePaths?.ToList() ?? [];
    }

    // For EF Core, which reads a kept proposal into the properties itself.
    private ProposedMod()
    {
        ModDraft = null!;
        SourcePath = string.Empty;

        _files = [];
        _manualReviewReasons = [];
        _missingFilePaths = [];
        _leftOutFilePaths = [];
        _unusedFilePaths = [];
    }

    /// <summary>
    /// Where one of the mod's unused files (<see cref="UnusedFilePaths"/>) is on disk.
    /// </summary>
    public string GetUnusedFileSourcePath(string unusedFilePath) =>
        Path.Combine(SourcePath, unusedFilePath.Replace('/', Path.DirectorySeparatorChar));

    /// <summary>
    /// Give the mod, which has no preview of its own, the preview created from its bundles at <paramref name="path"/>; it
    /// is uploaded with the mod as any preview.
    /// </summary>
    /// <exception cref="InvalidOperationException">The mod has a preview already.</exception>
    public void UseCreatedPreview(string path)
    {
        if (PreviewImagePath is not null)
            throw new InvalidOperationException("The mod has a preview already.");

        PreviewImagePath = path;
        IsPreviewCreated = true;
        ModDraft.HasPreviewImage = true;
    }

    /// <summary>
    /// Keeps the files at <paramref name="unusedFilePaths"/> (paths inside <see cref="SourcePath"/>, in their order) with
    /// the mod as its unused files, and has the draft announce them.
    /// </summary>
    internal void KeepUnusedFiles(IReadOnlyList<string> unusedFilePaths)
    {
        _unusedFilePaths.Clear();
        _unusedFilePaths.AddRange(unusedFilePaths);
        ModDraft.UnusedFilePaths = unusedFilePaths.ToList();
    }

    /// <summary>
    /// Marks the mod for a manual review for one more reason. The reasons stay in the order of their values, each once;
    /// the planner adds some only once the whole plan is known.
    /// </summary>
    internal void AddManualReviewReason(ManualReviewReason reason)
    {
        if (_manualReviewReasons.Contains(reason))
            return;

        _manualReviewReasons.Add(reason);
        _manualReviewReasons.Sort();
    }

    /// <summary>
    /// Gives the mod the <paramref name="files"/> placed where their bundles say they go, in their fixed order (see
    /// <see cref="ImportPlanBuilder.SortFiles"/>), and leaves out the files at <paramref name="leftOutFilePaths"/>, marking
    /// the mod for a manual review when there are any. The draft's target paths follow, and so does its kind, which the
    /// files decide in every layout, the suite's own format included.
    /// </summary>
    internal void PlaceFiles(IReadOnlyList<ProposedFile> files, IReadOnlyList<string> leftOutFilePaths)
    {
        _files.Clear();
        _files.AddRange(files);
        _leftOutFilePaths.Clear();
        _leftOutFilePaths.AddRange(leftOutFilePaths);

        if (_leftOutFilePaths.Count > 0)
            AddManualReviewReason(ManualReviewReason.FilesLeftOut);

        ModDraft.FilePaths = GetKnownTargetPaths(files);
        (string category, string? subCategory) = ModCategoryRules.Classify(files);
        ModDraft.Category = category;
        ModDraft.SubCategory = subCategory;
    }

    // The target paths of the files the planner placed; one it has not placed yet has none, and is left out of the mod
    // once the recognizers are done (BundlePlacer).
    private static List<string> GetKnownTargetPaths(IReadOnlyList<ProposedFile> files)
    {
        IEnumerable<string> query =
            from file in files
            where file.TargetPath is not null
            select file.TargetPath!;

        return query.ToList();
    }

    /// <summary>
    /// Creates the proposed mods, filling in what the planner fills in the draft: the category from the files, and the
    /// target paths of the files whose game directory is known.
    /// </summary>
    internal static class Factory
    {
        /// <summary>
        /// A proposed mod with these <paramref name="files"/>, which must already be in their fixed order (see
        /// <see cref="ImportPlanBuilder.SortFiles"/>).
        /// </summary>
        internal static ProposedMod Create(string name, IReadOnlyList<ProposedFile> files, string? previewImagePath, string sourcePath, ModLayout layout)
        {
            (string category, string? subCategory) = ModCategoryRules.Classify(files);

            ModDraftStart draft = new ModDraftStart
            {
                Name = name,
                Category = category,
                SubCategory = subCategory,
                FilePaths = GetKnownTargetPaths(files),
                HasPreviewImage = previewImagePath is not null
            };

            return new ProposedMod(draft, files, previewImagePath, sourcePath, layout, []);
        }

        /// <summary>
        /// A mod in the suite's own format: its details, its preview's placement and its tags as its metadata file
        /// (<paramref name="metadataFile"/>) has them (its kind follows from the files once they are placed), with these <paramref name="files"/> (those of its listed files that
        /// are there, in their fixed order), marked for a manual review for each of <paramref name="manualReviewReasons"/>,
        /// and without the listed files at <paramref name="missingFilePaths"/>. A placement outside its limits is left for
        /// the middle.
        /// </summary>
        internal static ProposedMod CreateFromMetadataFile(ModMetadataFile metadataFile, IReadOnlyList<ProposedFile> files, string? previewImagePath, string sourcePath, IReadOnlyList<ManualReviewReason> manualReviewReasons, IReadOnlyList<string> missingFilePaths)
        {
            ModDraftStart draft = new ModDraftStart
            {
                Name = metadataFile.Name,
                Description = metadataFile.Description,
                Authors = metadataFile.Authors.ToList(),
                Source = metadataFile.Source,
                Category = metadataFile.Category,
                SubCategory = metadataFile.SubCategory,
                ShipIds = metadataFile.ShipIds.ToList(),
                Tags = metadataFile.Tags.ToList(),
                FilePaths = GetKnownTargetPaths(files),
                HasPreviewImage = previewImagePath is not null,
                PreviewPlacement = metadataFile.PreviewPlacement.IsWithinLimits() ? metadataFile.PreviewPlacement.Copy() : new ModPreviewPlacement()
            };

            return new ProposedMod(draft, files, previewImagePath, sourcePath, ModLayout.MetadataFile, manualReviewReasons, missingFilePaths);
        }

        /// <summary>
        /// A mod split off a directory that holds several skins (a merged dump, or loose game directories): named after
        /// the skin's base name, without preview, and marked for a manual review because the name is a game code.
        /// </summary>
        internal static ProposedMod CreateSplitMod(string baseName, IEnumerable<ProposedFile> files, string sourcePath, ModLayout layout)
        {
            ProposedMod mod = Create(baseName, ImportPlanBuilder.SortFiles(files), null, sourcePath, layout);
            mod.AddManualReviewReason(ManualReviewReason.SplitFromDump);
            return mod;
        }

        /// <summary>
        /// A mod split off <paramref name="source"/>, which held files of more than one type: with the same source and
        /// layout, without preview, and marked for a manual review because of its name.
        /// </summary>
        internal static ProposedMod CreateSplitByType(ProposedMod source, string name, IReadOnlyList<ProposedFile> files)
        {
            ProposedMod mod = Create(name, files, null, source.SourcePath, source.Layout);
            mod.AddManualReviewReason(ManualReviewReason.SplitByType);
            return mod;
        }
    }
}
