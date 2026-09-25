using AzurLaneModManager.MobileApp.Pages;
using AzurLaneModManager.MobileApp.ShizukuAccess.Connection;

namespace AzurLaneModManager.MobileApp.Services;

/// <summary>
/// Opens the Shizuku form on top of whatever is showing. The single entry point for "Shizuku is not available".
/// </summary>
public sealed class ShizukuFormLauncher : IShizukuFormLauncher
{
    private readonly ShizukuService _shizukuService;
    private readonly ShizukuPage _shizukuPage;

    public ShizukuFormLauncher(ShizukuService shizukuService, ShizukuPage shizukuPage)
    {
        _shizukuService = shizukuService;
        _shizukuPage = shizukuPage;
    }

    public Task ShowAsync()
    {
        return MainThread.InvokeOnMainThreadAsync(ShowOnMainThreadAsync);
    }

    public Task ShowIfUnavailableAsync()
    {
        if (_shizukuService.State == ShizukuState.Ready)
            return Task.CompletedTask;

        return ShowAsync();
    }

    private async Task ShowOnMainThreadAsync()
    {
        INavigation? navigation = Application.Current?.Windows.FirstOrDefault()?.Page?.Navigation;
        if (navigation is null || navigation.ModalStack.Contains(_shizukuPage))
            return;

        await navigation.PushModalAsync(_shizukuPage);
    }
}
