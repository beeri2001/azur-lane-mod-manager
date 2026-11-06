using AzurLaneModManager.ApiContract.Updates;

namespace AzurLaneModManager.Updates;

/// <summary>
/// What the app's update check found.
/// </summary>
public sealed class UpdateStatus
{
    public UpdateState State { get; }

    /// <summary>
    /// The latest release, when the mod server found one.
    /// </summary>
    public ReleaseInfo? Release { get; }

    /// <summary>
    /// Whether the mod server's own build is older than the release.
    /// </summary>
    public bool IsModServerOutdated { get; }

    public UpdateStatus(UpdateState state, ReleaseInfo? release, bool isModServerOutdated)
    {
        State = state;
        Release = release;
        IsModServerOutdated = isModServerOutdated;
    }
}
