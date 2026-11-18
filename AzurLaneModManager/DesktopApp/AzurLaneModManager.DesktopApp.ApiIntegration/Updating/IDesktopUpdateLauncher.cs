namespace AzurLaneModManager.DesktopApp.ApiIntegration.Updating;

/// <summary>
/// Starts the new release's launcher, which swaps in the desktop app's new version once this program has ended.
/// </summary>
public interface IDesktopUpdateLauncher
{
    /// <summary>
    /// Starts the launcher unpacked into the update directory of <paramref name="releaseDirectory"/>.
    /// </summary>
    /// <returns>Whether the launcher was started.</returns>
    bool TryStart(string releaseDirectory);
}
