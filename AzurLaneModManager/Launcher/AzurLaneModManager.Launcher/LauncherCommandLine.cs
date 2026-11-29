namespace AzurLaneModManager.Launcher;

/// <summary>
/// A launcher's command line, read by <see cref="LauncherCommandLineParser"/>.
/// </summary>
public sealed class LauncherCommandLine
{
    /// <summary>
    /// Whether to swap in the new version from the launcher's update directory before the program starts ("--apply-update").
    /// </summary>
    public bool ApplyUpdate { get; }

    /// <summary>
    /// The processes to wait for before anything else ("--wait-for-process=id", once for each).
    /// </summary>
    public IReadOnlyList<int> ProcessIdsToWaitFor { get; }

    /// <summary>
    /// The other arguments, in their order, for the program the launcher starts.
    /// </summary>
    public IReadOnlyList<string> PassedOnArguments { get; }

    public LauncherCommandLine(bool applyUpdate, IReadOnlyList<int> processIdsToWaitFor, IReadOnlyList<string> passedOnArguments)
    {
        ApplyUpdate = applyUpdate;
        ProcessIdsToWaitFor = processIdsToWaitFor;
        PassedOnArguments = passedOnArguments;
    }
}
