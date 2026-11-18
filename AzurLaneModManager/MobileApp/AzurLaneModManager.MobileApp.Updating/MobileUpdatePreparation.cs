namespace AzurLaneModManager.MobileApp.Updating;

/// <summary>
/// What <see cref="MobileUpdateService.PrepareAsync"/> ended with.
/// </summary>
public sealed class MobileUpdatePreparation
{
    public MobileUpdatePreparationOutcome Outcome { get; }

    /// <summary>
    /// The downloaded APK; null unless <see cref="Outcome"/> is <see cref="MobileUpdatePreparationOutcome.Ready"/>.
    /// </summary>
    public string? ApkPath { get; }

    /// <summary>
    /// The commit of the release the APK belongs to; null unless <see cref="Outcome"/> is <see cref="MobileUpdatePreparationOutcome.Ready"/>.
    /// </summary>
    public string? TargetCommit { get; }

    public MobileUpdatePreparation(MobileUpdatePreparationOutcome outcome, string? apkPath, string? targetCommit)
    {
        Outcome = outcome;
        ApkPath = apkPath;
        TargetCommit = targetCommit;
    }
}
