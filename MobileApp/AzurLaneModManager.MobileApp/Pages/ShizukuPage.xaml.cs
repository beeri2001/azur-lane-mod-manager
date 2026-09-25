using AzurLaneModManager.MobileApp.ShizukuAccess.Connection;
using AzurLaneModManager.MobileApp.Theme;

namespace AzurLaneModManager.MobileApp.Pages;

/// <summary>
/// The single place for everything Shizuku: shows where the connection stands and offers the action for it.
/// Closes by itself when Shizuku becomes ready, and can always be dismissed.
/// </summary>
public partial class ShizukuPage : ContentPage
{
    private readonly ShizukuService _shizukuService;

    public ShizukuPage(ShizukuService shizukuService)
    {
        _shizukuService = shizukuService;

        InitializeComponent();
        ShowState(_shizukuService.State);
    }

    protected override void OnAppearing()
    {
        base.OnAppearing();

        _shizukuService.StateChanged += OnShizukuStateChanged;
        ShowState(_shizukuService.State);
    }

    protected override void OnDisappearing()
    {
        base.OnDisappearing();

        _shizukuService.StateChanged -= OnShizukuStateChanged;
    }

    private async void OnShizukuStateChanged(object? sender, EventArgs eventArgs)
    {
        ShowState(_shizukuService.State);

        if (_shizukuService.State == ShizukuState.Ready)
            await CloseAsync();
    }

    private void ShowState(ShizukuState state)
    {
        MainThreadGuard.ThrowIfNotOnMainThread();

        (string status, string detail, string? actionText) = state switch
        {
            ShizukuState.NotInstalled => (
                "Shizuku is not installed",
                "This app needs Shizuku to read and change the game's files.",
                "Get Shizuku"),
            ShizukuState.NotRunning => (
                "Shizuku is not running",
                "Open Shizuku and tap Start, then come back here.",
                "Open Shizuku"),
            ShizukuState.PermissionRequired => (
                "Permission needed",
                "Allow this app in Shizuku so it can read and change the game's files.",
                "Grant permission"),
            ShizukuState.PermissionDenied => (
                "Permission denied",
                "Allow this app in Shizuku's list of authorized apps, then come back here.",
                "Open Shizuku"),
            ShizukuState.Ready => (
                "Shizuku is ready",
                "This app can access the game's files.",
                null),
            _ => (state.ToString(), string.Empty, null)
        };

        _statusLabel.Text = status;
        _statusChip.BackgroundColor = state.ToColor();
        _detailLabel.Text = detail;
        _actionButton.Text = actionText;
        _actionButton.IsVisible = actionText is not null;
    }

    private async void OnActionButtonClicked(object? sender, EventArgs eventArgs)
    {
        try
        {
            switch (_shizukuService.State)
            {
                case ShizukuState.PermissionRequired:
                    await _shizukuService.RequestPermissionAsync();
                    break;
                case ShizukuState.Ready:
                    break;
                default:
                    _shizukuService.OpenShizuku();
                    break;
            }
        }
        catch (Exception exception)
        {
            System.Diagnostics.Debug.WriteLine($"[{nameof(ShizukuPage)}] Shizuku action failed: {exception}");
        }
    }

    private async void OnCloseButtonClicked(object? sender, EventArgs eventArgs)
    {
        await CloseAsync();
    }

    private async Task CloseAsync()
    {
        try
        {
            if (Navigation.ModalStack.Contains(this))
                await Navigation.PopModalAsync();
        }
        catch (Exception exception)
        {
            System.Diagnostics.Debug.WriteLine($"[{nameof(ShizukuPage)}] Closing the Shizuku form failed: {exception}");
        }
    }
}
