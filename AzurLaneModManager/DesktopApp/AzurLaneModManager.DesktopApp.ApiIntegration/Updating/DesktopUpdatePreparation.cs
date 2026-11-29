namespace AzurLaneModManager.DesktopApp.ApiIntegration.Updating;

/// <summary>
/// What preparing the desktop app's update found (<see cref="DesktopUpdateService.PrepareAsync"/>).
/// </summary>
public sealed class DesktopUpdatePreparation
{
    public DesktopUpdatePreparationOutcome Outcome { get; }

    /// <summary>
    /// The commit of the release being updated to, when <see cref="Outcome"/> is <see cref="DesktopUpdatePreparationOutcome.Ready"/>.
    /// </summary>
    public string? TargetCommit { get; }

    /// <summary>
    /// Whether the mod server's own build is behind the release, so it should update too.
    /// </summary>
    public bool IsModServerOutdated { get; }

    /// <summary>
    /// Whether the mod server's own build is known to be the release's; false also for a build that cannot be compared.
    /// </summary>
    public bool IsModServerUpToDate { get; }

    public DesktopUpdatePreparation(DesktopUpdatePreparationOutcome outcome, string? targetCommit, bool isModServerOutdated, bool isModServerUpToDate = false)
    {
        Outcome = outcome;
        TargetCommit = targetCommit;
        IsModServerOutdated = isModServerOutdated;
        IsModServerUpToDate = isModServerUpToDate;
    }

    /// <summary>
    /// Whether the updated app may no longer match the mod server, after the mod server gave <paramref name="answer"/>.
    /// Without a newer zip to update from, a mod server known to be up to date already matches.
    /// </summary>
    public bool MayStopMatchingModServer(ModServerUpdateAnswer answer) =>
        answer != ModServerUpdateAnswer.Updating && (answer != ModServerUpdateAnswer.NoNewerZip || !IsModServerUpToDate);
}
