namespace AzurLaneModManager.Releases;

/// <summary>
/// A launcher's own command line arguments.
/// They stay the same in every version, since a program of one version starts the launcher of the next.
/// </summary>
public static class LauncherArguments
{
    /// <summary>
    /// Swaps in the program's new version from its update directory (<see cref="ReleaseLayout.UpdateDirectoryName"/>) before it starts it.
    /// </summary>
    public const string ApplyUpdate = "--apply-update";

    /// <summary>
    /// Followed by a process id: the launcher waits for that process to end first.
    /// </summary>
    public const string WaitForProcessPrefix = "--wait-for-process=";
}
