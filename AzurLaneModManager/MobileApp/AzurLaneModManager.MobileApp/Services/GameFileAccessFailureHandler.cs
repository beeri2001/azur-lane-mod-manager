using AzurLaneModManager.AzurLaneFiles.Exceptions;
using AzurLaneModManager.MobileApp.ShizukuAccess.Connection;
using AzurLaneModManager.Mvvm;

namespace AzurLaneModManager.MobileApp.Services;

/// <summary>
/// The mobile app's <see cref="ICommandFailureHandler"/>: an action the user started that could not reach the game's files
/// (Shizuku is not running or has not allowed the app) opens the Shizuku form, wherever the action was started. Every
/// other failure is reported as before, and only logged. Work the app starts by itself, such as the check of the
/// installed mods, catches this failure itself and stays quiet.
/// </summary>
public sealed class GameFileAccessFailureHandler : ICommandFailureHandler
{
    private readonly IShizukuFormLauncher _shizukuFormLauncher;

    public GameFileAccessFailureHandler(IShizukuFormLauncher shizukuFormLauncher)
    {
        _shizukuFormLauncher = shizukuFormLauncher;
    }

    public async Task<bool> TryHandleAsync(Exception exception)
    {
        if (exception is not AzurLaneFileAccessUnavailableException)
            return false;

        await _shizukuFormLauncher.ShowAsync();

        return true;
    }

    public Task NotifyReportedAsync(Exception exception, string commandName) =>
        Task.CompletedTask;
}
