using AzurLaneModManager.Importing.Models.Reviewing;

namespace AzurLaneModManager.DesktopApp.ApiIntegration.Uploading;

/// <summary>
/// How the upload of one reviewed mod ended.
/// </summary>
public sealed class ModUploadResult
{
    public ReviewedMod Mod { get; }

    public ModUploadOutcome Outcome { get; }

    public ModUploadResult(ReviewedMod mod, ModUploadOutcome outcome)
    {
        Mod = mod;
        Outcome = outcome;
    }
}
