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

    public DesktopUpdatePreparation(DesktopUpdatePreparationOutcome outcome, string? targetCommit, bool isModServerOutdated)
    {
        Outcome = outcome;
        TargetCommit = targetCommit;
        IsModServerOutdated = isModServerOutdated;
    }
}
