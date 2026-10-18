using AzurLaneModManager.Importing.Models.Planning;
using AzurLaneModManager.Importing.Models.Reviewing;

namespace AzurLaneModManager.DesktopApp.Uploads;

/// <summary>
/// A reviewed mod whose upload failed, as it is kept on this PC to be checked and uploaded again: the proposal (its files
/// and preview on this PC, and its draft with the user's edits), the rest of the review, why it failed, and the draft it
/// left on the mod server, if any.
/// </summary>
public sealed class FailedUpload
{
    public Guid Id { get; }

    /// <summary>
    /// The proposal, with the user's edits in its <see cref="ProposedMod.ModDraft"/>.
    /// </summary>
    public ProposedMod ProposedMod { get; }

    public bool IsChecked { get; }

    public string? ChosenGameDirectory { get; }

    public ModUploadOutcome Outcome { get; }

    /// <summary>
    /// The draft the upload left on the mod server, which holds the mod's name there; null when it left none, or once it
    /// was dropped.
    /// </summary>
    public Guid? LeftDraftId { get; }

    public DateTime FailedAtUtc { get; }

    public FailedUpload(Guid id, ProposedMod proposedMod, bool isChecked, string? chosenGameDirectory, ModUploadOutcome outcome, Guid? leftDraftId, DateTime failedAtUtc)
    {
        Id = id;
        ProposedMod = proposedMod;
        IsChecked = isChecked;
        ChosenGameDirectory = chosenGameDirectory;
        Outcome = outcome;
        LeftDraftId = leftDraftId;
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

    /// <summary>
    /// The same failed upload, without the draft it left on the mod server, once that was dropped.
    /// </summary>
    public FailedUpload WithoutLeftDraft() =>
        new FailedUpload(Id, ProposedMod, IsChecked, ChosenGameDirectory, Outcome, null, FailedAtUtc);

    public static class Factory
    {
        /// <summary>
        /// The failed upload of <paramref name="result"/>, failed now. A mod that failed before
        /// (<paramref name="earlierFailedUpload"/>, the failed upload it was checked again from) keeps that one's id, so it
        /// takes its place; when it left no draft on the mod server, the draft the earlier failure left, not dropped yet,
        /// is kept.
        /// </summary>
        public static FailedUpload Create(ModUploadResult result, FailedUpload? earlierFailedUpload) =>
            new FailedUpload(earlierFailedUpload?.Id ?? Guid.NewGuid(), result.Mod.ProposedMod, result.Mod.IsChecked, result.Mod.ChosenGameDirectory, result.Outcome, result.LeftDraftId ?? earlierFailedUpload?.LeftDraftId, DateTime.UtcNow);
    }
}
