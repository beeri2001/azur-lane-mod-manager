using AzurLaneModManager.MobileApp.ViewModels;
using AzurLaneModManager.Ui.Services;

namespace AzurLaneModManager.MobileApp.Services;

/// <summary>
/// Opens the Shizuku form on top of whatever is showing.
/// The single entry point for "Shizuku is not available"; an action that fails on it reaches it through <see cref="GameFileAccessFailureHandler"/>.
/// </summary>
public sealed class ShizukuFormLauncher
{
    private readonly INavigationService _navigationService;

    public ShizukuFormLauncher(INavigationService navigationService)
    {
        _navigationService = navigationService;
    }

    /// <summary>
    /// Open the Shizuku form.
    /// Does nothing when it is already open.
    /// </summary>
    public Task ShowAsync() =>
        _navigationService.PushModalAsync<ShizukuViewModel>();
}
