using AzurLaneModManager.Importing.Models.Reviewing;

namespace AzurLaneModManager.DesktopApp.Uploads;

/// <summary>
/// How the upload of one reviewed mod ended.
/// </summary>
public sealed class ModUploadResult
{
    public ReviewedMod Mod { get; }

    public ModUploadOutcome Outcome { get; }

    /// <summary>
    /// The draft a failed upload left on the mod server, which the mod's next upload goes on with; null when it left
    /// none.
    /// </summary>
    public Guid? LeftDraftId { get; }

    public ModUploadResult(ReviewedMod mod, ModUploadOutcome outcome, Guid? leftDraftId)
    {
        Mod = mod;
        Outcome = outcome;
        LeftDraftId = leftDraftId;
    }
}
