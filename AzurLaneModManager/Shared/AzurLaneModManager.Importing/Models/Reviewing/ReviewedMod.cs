using AzurLaneModManager.AzurLaneFiles;
using AzurLaneModManager.Importing.Models.Planning;
using AzurLaneModManager.Importing.Rules;
using AzurLaneModManager.Mods;

namespace AzurLaneModManager.Importing.Models.Reviewing;

/// <summary>
/// A proposed mod as the user reviews it. They change its draft (<see cref="Draft"/>, the proposal's own
/// <see cref="ProposedMod.ModDraft"/>, which is what is sent to the mod server): its name, ship, category and
/// subcategory, and the game directory of the files the importer could not place (<see cref="ChooseGameDirectory"/>).
/// Besides that, whether it is imported at all, and, for a mod that needs it (<see cref="NeedsCheck"/>), whether they
/// checked it.
/// </summary>
public sealed class ReviewedMod
{
    // The manual review reasons the user has to tick Checked for; the others are problems the review finds itself.
    private static readonly IReadOnlySet<ManualReviewReason> ReasonsToCheck = new HashSet<ManualReviewReason>
    {
        ManualReviewReason.SplitFromDump,
        ManualReviewReason.ListedFileMissing,
        ManualReviewReason.ListedFileChanged,
        ManualReviewReason.PreviewMissing,
        ManualReviewReason.PlacementOutOfLimits
    };

    private IReadOnlyList<ProposedFile> _files;

    public ProposedMod ProposedMod { get; }

    /// <summary>
    /// The mod's metadata and the game paths of its files, as they will be sent to the mod server.
    /// </summary>
    public ModDraftStart Draft => ProposedMod.ModDraft;

    /// <summary>
    /// Whether the mod is imported; true until the user leaves it out.
    /// </summary>
    public bool IsIncluded { get; set; } = true;

    /// <summary>
    /// Whether the user checked the mod; only needed for a mod that needs a check (<see cref="NeedsCheck"/>).
    /// </summary>
    public bool IsChecked { get; set; }

    /// <summary>
    /// Whether the user has to check the mod before it is uploaded: it was split from a dump, so its name is the game's
    /// code, or it is in the suite's own format and changed since it was exported (<see cref="CheckReasons"/>).
    /// </summary>
    public bool NeedsCheck => CheckReasons.Count > 0;

    /// <summary>
    /// The reasons the user has to check the mod for, in the order of their values; empty when it needs no check.
    /// </summary>
    public IReadOnlyList<ManualReviewReason> CheckReasons { get; }

    /// <summary>
    /// Whether some files have no game directory from the importer (a loose bundle): they take
    /// <see cref="ChosenGameDirectory"/>.
    /// </summary>
    public bool HasFilesWithoutGameDirectory { get; }

    /// <summary>
    /// The game directory chosen for the files the importer could not place, or null while none is chosen.
    /// </summary>
    public string? ChosenGameDirectory { get; private set; }

    /// <summary>
    /// The mod's files, with the chosen game directory for those the importer could not place.
    /// </summary>
    public IReadOnlyList<ProposedFile> Files => _files;

    /// <summary>
    /// The source paths of the mod's files that turned out not to be Unity bundles (<see cref="MarkNotBundles"/>), so
    /// not game files; empty until the review checked them.
    /// </summary>
    public IReadOnlySet<string> NotBundlePaths { get; private set; } = new HashSet<string>();

    public ReviewedMod(ProposedMod proposedMod)
    {
        ProposedMod = proposedMod;

        _files = proposedMod.Files;
        HasFilesWithoutGameDirectory = proposedMod.Files.Any(file => file.GameDirectory is null);

        IEnumerable<ManualReviewReason> checkReasonQuery =
            from reason in proposedMod.ManualReviewReasons
            where ReasonsToCheck.Contains(reason)
            select reason;

        CheckReasons = checkReasonQuery.ToList();
    }

    /// <summary>
    /// Put the files the importer could not place into <paramref name="gameDirectory"/>: the draft gets their game
    /// paths, and the category, subcategory and tags the importer would give a mod with those files.
    /// </summary>
    /// <exception cref="InvalidOperationException">The mod has no files without a game directory.</exception>
    /// <exception cref="ArgumentException"><paramref name="gameDirectory"/> is not a known game directory.</exception>
    public void ChooseGameDirectory(string gameDirectory)
    {
        if (!HasFilesWithoutGameDirectory)
            throw new InvalidOperationException("Every file of this mod has its game directory already.");

        string knownGameDirectory = KnownGameDirectories.FindExactMatch(gameDirectory)
            ?? throw new ArgumentException($"'{gameDirectory}' is not a known game directory.", nameof(gameDirectory));

        IEnumerable<ProposedFile> placedFileQuery =
            from file in ProposedMod.Files
            select PlaceFile(file, knownGameDirectory);

        ChosenGameDirectory = knownGameDirectory;
        _files = placedFileQuery.ToList();

        IEnumerable<string> targetPathQuery =
            from file in _files
            select file.TargetPath!;

        Draft.FilePaths = targetPathQuery.ToList();
        (Draft.Category, Draft.SubCategory) = ModCategoryRules.Classify(Draft.Name, _files);
        Draft.Tags = ModCategoryRules.GetTags(_files);
    }

    /// <summary>
    /// Note the files (by their <see cref="ProposedFile.SourcePath"/>) that are not Unity bundles; they keep the mod from
    /// being uploaded.
    /// </summary>
    public void MarkNotBundles(IEnumerable<string> sourcePaths) =>
        NotBundlePaths = new HashSet<string>(sourcePaths, StringComparer.OrdinalIgnoreCase);

    /// <summary>
    /// Leave the leading and trailing spaces out of the draft's name and ship, and an empty ship or subcategory as none:
    /// for when it is sent.
    /// </summary>
    public void TrimDraft()
    {
        Draft.Name = Draft.Name.Trim();
        Draft.CharacterOrShip = string.IsNullOrWhiteSpace(Draft.CharacterOrShip) ? null : Draft.CharacterOrShip.Trim();
        Draft.SubCategory = string.IsNullOrWhiteSpace(Draft.SubCategory) ? null : Draft.SubCategory;
    }

    // A file the importer could not place goes into the chosen game directory; the others stay where they are.
    private static ProposedFile PlaceFile(ProposedFile file, string gameDirectory) =>
        file.GameDirectory is null ? new ProposedFile(file.SourcePath, file.FileName, gameDirectory, file.IsChangedSinceExport) : file;

    public static class Factory
    {
        /// <summary>
        /// A reviewed mod as it was kept: <paramref name="proposedMod"/>'s draft holds the user's edits, and the chosen
        /// game directory places the files again without classifying the mod again, so the category the user chose stays.
        /// </summary>
        /// <exception cref="InvalidOperationException">
        /// <paramref name="chosenGameDirectory"/> is given, but the mod has no files without a game directory.
        /// </exception>
        /// <exception cref="ArgumentException"><paramref name="chosenGameDirectory"/> is not a known game directory.</exception>
        public static ReviewedMod Restore(ProposedMod proposedMod, bool isIncluded, bool isChecked, string? chosenGameDirectory)
        {
            ReviewedMod mod = new ReviewedMod(proposedMod)
            {
                IsIncluded = isIncluded,
                IsChecked = isChecked
            };
            if (chosenGameDirectory is null)
                return mod;

            ModDraftStart draft = mod.Draft;
            (string category, string? subCategory, List<string> tags) = (draft.Category, draft.SubCategory, draft.Tags);
            mod.ChooseGameDirectory(chosenGameDirectory);
            (draft.Category, draft.SubCategory, draft.Tags) = (category, subCategory, tags);

            return mod;
        }
    }
}
