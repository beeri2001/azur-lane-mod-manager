using AzurLaneModManager.MobileApp.ShizukuAccess.Connection;
using AzurLaneModManager.MobileApp.ViewModels;
using AzurLaneModManager.Ui.Services;

namespace AzurLaneModManager.MobileApp.Services;

/// <summary>
/// Opens the Shizuku form on top of whatever is showing. The single entry point for "Shizuku is not available"; an action
/// that fails on it reaches it through <see cref="GameFileAccessFailureHandler"/>.
/// </summary>
public sealed class ShizukuFormLauncher : IShizukuFormLauncher
{
    private readonly INavigationService _navigationService;

    public ShizukuFormLauncher(INavigationService navigationService)
    {
        _navigationService = navigationService;
    }

    public Task ShowAsync() =>
        _navigationService.PushModalAsync<ShizukuViewModel>();
}
