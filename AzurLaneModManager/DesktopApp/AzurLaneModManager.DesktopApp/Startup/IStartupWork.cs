namespace AzurLaneModManager.DesktopApp.Startup;

/// <summary>
/// Work that starts with the app, in the background, while the window shows. Registered as one of the
/// <see cref="IStartupWork"/> services, it is run once by the app (<see cref="App"/>), which reports a failure.
/// </summary>
public interface IStartupWork
{
    /// <summary>
    /// What the work does, for the report when it fails.
    /// </summary>
    string Description { get; }

    Task RunAsync();
}
