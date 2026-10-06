using AzurLaneModManager.MobileApp.ShizukuAccess.Connection;
using AzurLaneModManager.MobileApp.ViewModels;
using AzurLaneModManager.Ui.Services;

namespace AzurLaneModManager.MobileApp.Services;

/// <summary>
/// Opens the Shizuku form on top of whatever is showing. The single entry point for "Shizuku is not available".
/// </summary>
public sealed class ShizukuFormLauncher : IShizukuFormLauncher
{
    private readonly ShizukuService _shizukuService;
    private readonly INavigationService _navigationService;

    public ShizukuFormLauncher(ShizukuService shizukuService, INavigationService navigationService)
    {
        _shizukuService = shizukuService;
        _navigationService = navigationService;
    }

    public Task ShowAsync() =>
        _navigationService.PushModalAsync<ShizukuViewModel>();

    public Task ShowIfUnavailableAsync()
    {
        if (_shizukuService.State == ShizukuState.Ready)
            return Task.CompletedTask;

        return ShowAsync();
    }
}
