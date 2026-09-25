using AzurLaneModManager.MobileApp.Prototyping;
using AzurLaneModManager.MobileApp.Services;
using AzurLaneModManager.MobileApp.ShizukuAccess.Connection;
using AzurLaneModManager.MobileApp.Theme;

namespace AzurLaneModManager.MobileApp.Pages;

/// <summary>
/// The home page. Opens the Shizuku form at startup when Shizuku is not available.
/// </summary>
public partial class MainPage : ContentPage
{
    private readonly ShizukuService _shizukuService;
    private readonly IShizukuFormLauncher _shizukuFormLauncher;
    private readonly ApiDiscoveryService _apiDiscoveryService;
    private readonly ModListPage _modListPage;
    private readonly DebugPage _debugPage;
    private bool _startupChecksDone;

    public MainPage(ShizukuService shizukuService, IShizukuFormLauncher shizukuFormLauncher, ApiDiscoveryService apiDiscoveryService, ModListPage modListPage, DebugPage debugPage)
    {
        _shizukuService = shizukuService;
        _shizukuFormLauncher = shizukuFormLauncher;
        _apiDiscoveryService = apiDiscoveryService;
        _modListPage = modListPage;
        _debugPage = debugPage;

        InitializeComponent();
        ShowState(_shizukuService.State);
        ShowApiState();
    }

    protected override void OnAppearing()
    {
        base.OnAppearing();

        _shizukuService.StateChanged += OnShizukuStateChanged;
        _apiDiscoveryService.StateChanged += OnApiDiscoveryStateChanged;
        ShowState(_shizukuService.State);
        ShowApiState();

        if (!_startupChecksDone)
        {
            _startupChecksDone = true;
            _apiDiscoveryService.Start();
            _ = ShowShizukuFormIfUnavailableAsync();
        }
    }

    protected override void OnDisappearing()
    {
        base.OnDisappearing();

        _shizukuService.StateChanged -= OnShizukuStateChanged;
        _apiDiscoveryService.StateChanged -= OnApiDiscoveryStateChanged;
    }

    private void OnApiDiscoveryStateChanged(object? sender, EventArgs eventArgs)
    {
        // The discovery reports from Android's own threads.
        MainThread.BeginInvokeOnMainThread(ShowApiState);
    }

    private void ShowApiState()
    {
        MainThreadGuard.ThrowIfNotOnMainThread();

        switch (_apiDiscoveryService.State)
        {
            case ApiDiscoveryState.Found when _apiDiscoveryService.Api is DiscoveredApi api:
                _apiStatusLabel.Text = $"Mod server: found at {api.BaseUri.Host}";
                _apiStatusChip.BackgroundColor = AppColors.StatusInstalled;
                break;
            case ApiDiscoveryState.NotFound:
                _apiStatusLabel.Text = "Mod server: not found (tap to search again)";
                _apiStatusChip.BackgroundColor = AppColors.StatusWarning;
                break;
            default:
                _apiStatusLabel.Text = "Mod server: searching...";
                _apiStatusChip.BackgroundColor = AppColors.StatusPending;
                break;
        }
    }

    private void OnApiStatusTapped(object? sender, TappedEventArgs eventArgs)
    {
        _apiDiscoveryService.Start();
    }

    // For networks where the automatic search cannot work: the address of the computer that runs the Api.
    private async void OnServerAddressButtonClicked(object? sender, EventArgs eventArgs)
    {
        try
        {
            string? address = await DisplayPromptAsync(
                "Mod server",
                "The address of the computer that runs the Api, for example 192.168.1.20",
                "Connect",
                "Cancel",
                initialValue: _apiDiscoveryService.SavedAddress ?? string.Empty,
                keyboard: Keyboard.Url);

            if (address is null)
                return;

            if (!await _apiDiscoveryService.UseAddressAsync(address))
                await DisplayAlertAsync("Could not connect", $"Nothing at '{address}' answered like the mod server. Check the address, that the Api is running, and that the firewall allows it.", "OK");
        }
        catch (Exception exception)
        {
            System.Diagnostics.Debug.WriteLine($"[{nameof(MainPage)}] Using the server address failed: {exception}");
        }
    }

    private void OnShizukuStateChanged(object? sender, EventArgs eventArgs)
    {
        ShowState(_shizukuService.State);
    }

    private void ShowState(ShizukuState state)
    {
        MainThreadGuard.ThrowIfNotOnMainThread();

        _shizukuStatusLabel.Text = $"Shizuku: {state}";
        _shizukuStatusChip.BackgroundColor = state.ToColor();
    }

    private async void OnShizukuSettingsButtonClicked(object? sender, EventArgs eventArgs)
    {
        try
        {
            await _shizukuFormLauncher.ShowAsync();
        }
        catch (Exception exception)
        {
            System.Diagnostics.Debug.WriteLine($"[{nameof(MainPage)}] Opening the Shizuku form failed: {exception}");
        }
    }

    private async void OnModLibraryButtonClicked(object? sender, EventArgs eventArgs)
    {
        try
        {
            await Navigation.PushAsync(_modListPage);
        }
        catch (Exception exception)
        {
            System.Diagnostics.Debug.WriteLine($"[{nameof(MainPage)}] Opening the mod library failed: {exception}");
        }
    }

    private async void OnDebugToolsButtonClicked(object? sender, EventArgs eventArgs)
    {
        try
        {
            await Navigation.PushAsync(_debugPage);
        }
        catch (Exception exception)
        {
            System.Diagnostics.Debug.WriteLine($"[{nameof(MainPage)}] Opening the debug tools failed: {exception}");
        }
    }

    private async Task ShowShizukuFormIfUnavailableAsync()
    {
        try
        {
            await _shizukuFormLauncher.ShowIfUnavailableAsync();
        }
        catch (Exception exception)
        {
            System.Diagnostics.Debug.WriteLine($"[{nameof(MainPage)}] Opening the Shizuku form at startup failed: {exception}");
        }
    }
}
