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

    /// <summary>
    /// Whether the mod server said the ship list it fetched last is of a newer format than its build reads, so its ships and skins are no longer updated; or the
    ///  list of characters that are not ships, which goes with it.
    /// </summary>
    public bool IsShipOrCharacterListTooNew { get; }

    /// <summary>
    /// The kinds of the release's files the mod server hands out (<see cref="ReleaseFileKinds"/>), ready or not; an app offers to update only when its own kind is
    ///  among them.
    /// </summary>
    public IReadOnlySet<string> OfferedFileKinds { get; }

    public UpdateStatus(UpdateState state, ReleaseInfo? release, bool isModServerOutdated, bool isShipOrCharacterListTooNew, IReadOnlySet<string> offeredFileKinds)
    {
        State = state;
        Release = release;
        IsModServerOutdated = isModServerOutdated;
        IsShipOrCharacterListTooNew = isShipOrCharacterListTooNew;
        OfferedFileKinds = offeredFileKinds;
    }
}
