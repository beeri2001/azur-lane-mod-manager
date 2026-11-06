namespace AzurLaneModManager.MobileApp.ViewModels;

/// <summary>
/// How an install or uninstall that the user asked for ended (see <see cref="ModInstallActions"/>): done, stopped by a problem to show, or not done without one
///  (the Shizuku form opened in its place, or the mod was already busy).
/// </summary>
public sealed class ModInstallResult
{
    /// <summary>
    /// Whether the mod was installed or uninstalled.
    /// </summary>
    public bool IsDone { get; }

    /// <summary>
    /// What stopped it, or null when it was done or when there is nothing to show.
    /// </summary>
    public ModInstallProblem? Problem { get; }

    public ModInstallResult(bool isDone, ModInstallProblem? problem)
    {
        IsDone = isDone;
        Problem = problem;
    }
}
