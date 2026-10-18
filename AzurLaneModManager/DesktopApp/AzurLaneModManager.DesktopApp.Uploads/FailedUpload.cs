using AzurLaneModManager.Importing.Models.Planning;
using AzurLaneModManager.Importing.Models.Reviewing;

namespace AzurLaneModManager.DesktopApp.Uploads;

/// <summary>
/// A reviewed mod whose upload failed, as it is kept on this PC to be checked and uploaded again: the proposal (its files
/// and preview on this PC, and its draft with the user's edits), the rest of the review, why it failed, and the draft it
/// left on a mod server, if any. A proposal has one failed upload at most, so the failed upload goes by the proposal's
/// <see cref="ProposedMod.Id"/>: a mod that is uploaded again from it takes its place.
/// </summary>
public sealed class FailedUpload
{
    /// <summary>
    /// The proposal, with the user's edits in its <see cref="ProposedMod.ModDraft"/>.
    /// </summary>
    public ProposedMod ProposedMod { get; }

    public bool IsChecked { get; }

    public string? ChosenGameDirectory { get; }

    public ModUploadOutcome Outcome { get; }

    /// <summary>
    /// The draft the upload left on <see cref="LeftDraftServer"/>, which holds the mod's name there; null when it left
    /// none, or once it was dropped.
    /// </summary>
    public Guid? LeftDraftId { get; }

    /// <summary>
    /// The address of the mod server that holds <see cref="LeftDraftId"/>; only there can the draft be dropped.
    /// </summary>
    public Uri? LeftDraftServer { get; }

    public DateTime FailedAtUtc { get; }

    public FailedUpload(ProposedMod proposedMod, bool isChecked, string? chosenGameDirectory, ModUploadOutcome outcome, Guid? leftDraftId, Uri? leftDraftServer, DateTime failedAtUtc)
    {
        ProposedMod = proposedMod;
        IsChecked = isChecked;
        ChosenGameDirectory = chosenGameDirectory;
        Outcome = outcome;
        LeftDraftId = leftDraftId;
        LeftDraftServer = leftDraftServer;
        FailedAtUtc = failedAtUtc;
    }

    // For EF Core, which reads a kept failed upload into the properties itself.
    private FailedUpload()
    {
        ProposedMod = null!;
    }

    /// <summary>
    /// The mod as the review had it, to review again.
    /// </summary>
    /// <exception cref="InvalidOperationException">The kept game directory does not fit the mod's files.</exception>
    /// <exception cref="ArgumentException">The kept game directory is not a known game directory.</exception>
    public ReviewedMod Restore() =>
        ReviewedMod.Factory.Restore(ProposedMod, isIncluded: true, IsChecked, ChosenGameDirectory);

    public static class Factory
    {
        /// <summary>
        /// The failed upload of <paramref name="result"/>, an upload to <paramref name="modServer"/> that failed now. When
        /// it left no draft there, the draft <paramref name="earlierFailedUpload"/> (the mod's failed upload before, if
        /// any) left and that was not dropped yet is kept.
        /// </summary>
        public static FailedUpload Create(ModUploadResult result, Uri modServer, FailedUpload? earlierFailedUpload)
        {
            ReviewedMod mod = result.Mod;
            if (result.LeftDraftId is not null)
                return new FailedUpload(mod.ProposedMod, mod.IsChecked, mod.ChosenGameDirectory, result.Outcome, result.LeftDraftId, modServer, DateTime.UtcNow);

            return new FailedUpload(mod.ProposedMod, mod.IsChecked, mod.ChosenGameDirectory, result.Outcome, earlierFailedUpload?.LeftDraftId, earlierFailedUpload?.LeftDraftServer, DateTime.UtcNow);
        }
    }
}
