using AzurLaneModManager.Events;

namespace AzurLaneModManager.DesktopApp.ApiIntegration.Discovery;

/// <summary>
/// A restart of the mod server through <see cref="ApiRestarter"/> started or ended.
/// </summary>
public sealed class ApiRestartChanged : AppEvent
{
    /// <summary>
    /// The address of the mod server that restarts; null once the restart ended and the search after it finished.
    /// </summary>
    public Uri? RestartingBaseUri { get; }

    public ApiRestartChanged(Uri? restartingBaseUri)
    {
        RestartingBaseUri = restartingBaseUri;
    }
}
