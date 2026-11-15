using AzurLaneModManager.AzurLaneFiles.Exceptions;

namespace AzurLaneModManager.AzurLaneFiles.Processes;

/// <summary>
/// Checks whether Azur Lane's own process is running.
/// Implementations decide how that is reached (for example through Shizuku).
/// </summary>
public interface IAzurLaneGameProcessChecker
{
    /// <summary>
    /// Whether Azur Lane is running right now: open, or minimised with its screens still there.
    /// A process of the game that Android started in the background without opening the game does not count.
    /// </summary>
    /// <exception cref="AzurLaneFileAccessUnavailableException">The check cannot be reached right now.</exception>
    Task<bool> IsGameRunningAsync(CancellationToken cancellationToken = default);
}
