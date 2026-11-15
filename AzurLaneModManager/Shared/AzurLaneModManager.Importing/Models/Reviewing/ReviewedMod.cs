using AzurLaneModManager.Importing.Models.Planning;
using AzurLaneModManager.Mods.Drafts;

namespace AzurLaneModManager.Importing.Models.Reviewing;

/// <summary>
/// A proposed mod as the user reviews it.
/// They change its draft (<see cref="Draft"/>, the proposal's own <see cref="ProposedMod.ModDraft"/>, which is what is sent to the mod server): its name, ships,
///  category and subcategory.
/// Besides that, whether it is imported at all, whether its unused files are kept with it (<see cref="KeepsUnusedFiles"/>), and, for a mod that needs it
///  (<see cref="NeedsCheck"/>), whether they checked it.
/// </summary>
public sealed class ReviewedMod
{
    // The manual review reasons the user has to tick Checked for; the others are problems the review finds itself.
    private static readonly IReadOnlySet<ManualReviewReason> ReasonsToCheck = new HashSet<ManualReviewReason>
    {
        ManualReviewReason.SplitFromDump,
        ManualReviewReason.SplitFromMixedTypeMod,
        ManualReviewReason.SkinNameAdded,
        ManualReviewReason.FilesLeftOut,
        ManualReviewReason.ListedFileMissing,
        ManualReviewReason.ListedFileChanged,
        ManualReviewReason.PreviewMissing,
        ManualReviewReason.PlacementOutOfLimits,
        ManualReviewReason.CharacterPainting,
        ManualReviewReason.ShipFromBundles
    };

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
    /// Whether the user has to check the mod before it is uploaded: it was split from a dump, so its name comes from its bundles, or off a mod with files of more than
    ///  one type, so its type is added to its name, it was named after its ship alone like another mod, so its skin's name is added, some of its files were left out,
    ///  it is in the suite's own format and changed since it was exported, or it is a character painting (<see cref="CheckReasons"/>).
    /// </summary>
    public bool NeedsCheck => CheckReasons.Count > 0;

    /// <summary>
    /// The reasons the user has to check the mod for, in the order of their values; empty when it needs no check.
    /// </summary>
    public IReadOnlyList<ManualReviewReason> CheckReasons { get; }

    /// <summary>
    /// The mod's files, each where its bundle says it goes.
    /// </summary>
    public IReadOnlyList<ProposedFile> Files => ProposedMod.Files;

    /// <summary>
    /// Whether the mod's directory holds files it does not install (<see cref="ProposedMod.UnusedFilePaths"/>).
    /// </summary>
    public bool HasUnusedFiles => ProposedMod.UnusedFilePaths.Count > 0;

    /// <summary>
    /// Whether the mod's unused files are uploaded and kept with it; true until the user leaves them out, as a draft that announces none of them says.
    /// </summary>
    public bool KeepsUnusedFiles
    {
        get => !HasUnusedFiles || Draft.UnusedFilePaths.Count > 0;
        set => Draft.UnusedFilePaths = value ? ProposedMod.UnusedFilePaths.ToList() : [];
    }

    public ReviewedMod(ProposedMod proposedMod)
    {
        ProposedMod = proposedMod;

        IEnumerable<ManualReviewReason> checkReasonQuery =
            from reason in proposedMod.ManualReviewReasons
            where ReasonsToCheck.Contains(reason)
            select reason;

        CheckReasons = checkReasonQuery.ToList();
    }

    /// <summary>
    /// Leave the leading and trailing spaces out of the draft's name, and an empty subcategory as none: for when it is sent.
    /// </summary>
    public void TrimDraft()
    {
        Draft.Name = Draft.Name.Trim();
        Draft.SubCategory = string.IsNullOrWhiteSpace(Draft.SubCategory) ? null : Draft.SubCategory;
    }

    public static class Factory
    {
        /// <summary>
        /// A reviewed mod as it was kept: <paramref name="proposedMod"/>'s draft holds the user's edits.
        /// </summary>
        public static ReviewedMod Restore(ProposedMod proposedMod, bool isIncluded, bool isChecked) =>
            new ReviewedMod(proposedMod)
            {
                IsIncluded = isIncluded,
                IsChecked = isChecked
            };
    }
}
