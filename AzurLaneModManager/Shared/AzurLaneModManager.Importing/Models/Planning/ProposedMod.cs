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

    public string? PreviewImagePath { get; }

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

    public ProposedMod(ModDraftStart modDraft, IReadOnlyList<ProposedFile> files, string? previewImagePath, string sourcePath, ModLayout layout, IReadOnlyList<ManualReviewReason> manualReviewReasons, IReadOnlyList<string>? missingFilePaths = null)
    {
        ModDraft = modDraft;
        PreviewImagePath = previewImagePath;
        SourcePath = sourcePath;
        Layout = layout;

        Id = Guid.NewGuid();
        _files = files.ToList();
        _manualReviewReasons = manualReviewReasons.ToList();
        _missingFilePaths = missingFilePaths?.ToList() ?? [];
    }

    // For EF Core, which reads a kept proposal into the properties itself.
    private ProposedMod()
    {
        ModDraft = null!;
        SourcePath = string.Empty;

        _files = [];
        _manualReviewReasons = [];
        _missingFilePaths = [];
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
    /// Creates the proposed mods, filling in what the planner fills in the draft: the category and the tags from the
    /// files (or from the metadata file of a mod in the suite's own format), and the target paths of the files whose
    /// game directory is known.
    /// </summary>
    internal static class Factory
    {
        /// <summary>
        /// A proposed mod with these <paramref name="files"/>, which must already be in their fixed order (see
        /// <see cref="ImportPlanBuilder.SortFiles"/>).
        /// </summary>
        internal static ProposedMod Create(string name, string? ship, IReadOnlyList<ProposedFile> files, string? previewImagePath, string sourcePath, ModLayout layout)
        {
            (string category, string? subCategory) = ModCategoryRules.Classify(name, files);

            // A file whose game directory is still unknown gets its target path once the user has chosen the directory.
            IEnumerable<string> knownTargetPathQuery =
                from file in files
                where file.TargetPath is not null
                select file.TargetPath!;

            List<string> knownTargetPaths = knownTargetPathQuery.ToList();

            ModDraftStart draft = new ModDraftStart
            {
                Name = name,
                Category = category,
                SubCategory = subCategory,
                CharacterOrShip = ship,
                Tags = ModCategoryRules.GetTags(files),
                FilePaths = knownTargetPaths,
                HasPreviewImage = previewImagePath is not null
            };

            return new ProposedMod(draft, files, previewImagePath, sourcePath, layout, []);
        }

        /// <summary>
        /// A mod in the suite's own format: its details, its preview's placement and its tags as its metadata file
        /// (<paramref name="metadataFile"/>) has them, with these <paramref name="files"/> (those of its listed files that
        /// are there, in their fixed order), marked for a manual review for each of <paramref name="manualReviewReasons"/>,
        /// and without the listed files at <paramref name="missingFilePaths"/>. A placement outside its limits is left for
        /// the middle.
        /// </summary>
        internal static ProposedMod CreateFromMetadataFile(ModMetadataFile metadataFile, IReadOnlyList<ProposedFile> files, string? previewImagePath, string sourcePath, IReadOnlyList<ManualReviewReason> manualReviewReasons, IReadOnlyList<string> missingFilePaths)
        {
            // A file without a game directory gets its target path once the user has chosen the directory.
            IEnumerable<string> targetPathQuery =
                from file in files
                where file.TargetPath is not null
                select file.TargetPath!;

            List<string> targetPaths = targetPathQuery.ToList();

            ModDraftStart draft = new ModDraftStart
            {
                Name = metadataFile.Name,
                Description = metadataFile.Description,
                Authors = metadataFile.Authors.ToList(),
                Source = metadataFile.Source,
                Category = metadataFile.Category,
                SubCategory = metadataFile.SubCategory,
                CharacterOrShip = metadataFile.CharacterOrShip,
                Tags = metadataFile.Tags.ToList(),
                FilePaths = targetPaths,
                HasPreviewImage = previewImagePath is not null,
                PreviewPlacement = metadataFile.PreviewPlacement.IsWithinLimits() ? metadataFile.PreviewPlacement.Copy() : new ModPreviewPlacement()
            };

            return new ProposedMod(draft, files, previewImagePath, sourcePath, ModLayout.MetadataFile, manualReviewReasons, missingFilePaths);
        }

        /// <summary>
        /// A mod split off a directory that holds several skins (a merged dump, or loose game directories): named after
        /// the skin's base name, without ship or preview, and marked for a manual review because the name is a game code.
        /// </summary>
        internal static ProposedMod CreateSplitMod(string baseName, IEnumerable<ProposedFile> files, string sourcePath, ModLayout layout)
        {
            ProposedMod mod = Create(baseName, null, ImportPlanBuilder.SortFiles(files), null, sourcePath, layout);
            mod.AddManualReviewReason(ManualReviewReason.SplitFromDump);
            return mod;
        }
    }
}
