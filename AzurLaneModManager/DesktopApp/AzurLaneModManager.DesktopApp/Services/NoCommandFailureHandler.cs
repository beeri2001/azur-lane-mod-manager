using AzurLaneModManager.Mvvm;

namespace AzurLaneModManager.DesktopApp.Services;

/// <summary>
/// The desktop app has no failures yet that ask something of the user, so every failure of a command is reported.
/// </summary>
public sealed class NoCommandFailureHandler : ICommandFailureHandler
{
    public Task<bool> TryHandleAsync(Exception exception) =>
        Task.FromResult(false);

    public Task NotifyReportedAsync(Exception exception) =>
        Task.CompletedTask;
}
