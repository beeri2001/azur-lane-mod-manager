using AzurLaneModManager.Core.AzurLaneFiles.Exceptions;

namespace AzurLaneModManager.Core.AzurLaneFiles;

/// <summary>
/// Checks whether Azur Lane's own process is running. Implementations decide how that is reached (for example
/// through Shizuku).
/// </summary>
public interface IAzurLaneGameProcessChecker
{
    /// <summary>
    /// Whether Azur Lane is running right now.
    /// </summary>
    /// <exception cref="AzurLaneFileAccessUnavailableException">The check cannot be reached right now.</exception>
    Task<bool> IsGameRunningAsync(CancellationToken cancellationToken = default);
}
