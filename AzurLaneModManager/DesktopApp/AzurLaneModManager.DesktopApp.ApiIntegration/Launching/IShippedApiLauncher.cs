namespace AzurLaneModManager.DesktopApp.ApiIntegration.Launching;

/// <summary>
/// Starts the Api that ships with the desktop app.
/// </summary>
public interface IShippedApiLauncher
{
    /// <summary>
    /// Start the shipped Api. Returns false when it is not where it was packed (it was moved, or this build has none), or
    /// Windows could not start it.
    /// </summary>
    bool TryStart();
}
