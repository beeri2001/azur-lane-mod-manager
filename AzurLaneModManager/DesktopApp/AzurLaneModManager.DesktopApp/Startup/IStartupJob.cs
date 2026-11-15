namespace AzurLaneModManager.DesktopApp.Startup;

/// <summary>
/// A job that starts with the app, in the background, while the window shows.
/// Registered as one of the <see cref="IStartupJob"/> services, it is run once by the app (<see cref="App"/>), which reports a failure.
/// </summary>
public interface IStartupJob
{
    /// <summary>
    /// What the job does, for the report when it fails.
    /// </summary>
    string Description { get; }

    Task RunAsync();
}
