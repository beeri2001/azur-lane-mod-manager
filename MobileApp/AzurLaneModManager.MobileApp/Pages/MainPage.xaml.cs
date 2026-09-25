using AzurLaneModManager.Core.Events;
using AzurLaneModManager.MobileApp.Events;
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
    private readonly ModSyncService _modSyncService;
    private readonly IEventBus _eventBus;
    private readonly ModListPage _modListPage;
    private readonly SettingsPage _settingsPage;
    private readonly DebugPage _debugPage;
    private IDisposable? _apiDiscoverySubscription;
    private IDisposable? _syncSubscription;
    private bool _startupChecksDone;

    public MainPage(ShizukuService shizukuService, IShizukuFormLauncher shizukuFormLauncher, ApiDiscoveryService apiDiscoveryService, ModSyncService modSyncService, IEventBus eventBus, ModListPage modListPage, SettingsPage settingsPage, DebugPage debugPage)
    {
        _shizukuService = shizukuService;
        _shizukuFormLauncher = shizukuFormLauncher;
        _apiDiscoveryService = apiDiscoveryService;
        _modSyncService = modSyncService;
        _eventBus = eventBus;
        _modListPage = modListPage;
        _settingsPage = settingsPage;
        _debugPage = debugPage;

        InitializeComponent();
        ShowState(_shizukuService.State);
        ShowApiState();
        ShowSyncState();
    }

    protected override void OnAppearing()
    {
        base.OnAppearing();

        _shizukuService.StateChanged += OnShizukuStateChanged;
        _apiDiscoverySubscription = _eventBus.Subscribe<ApiDiscoveryStateChanged>(OnApiDiscoveryStateChanged, EventDelivery.OnMainThread);
        _syncSubscription = _eventBus.Subscribe<SyncStateChanged>(OnSyncStateChanged, EventDelivery.OnMainThread);
        ShowState(_shizukuService.State);
        ShowApiState();
        ShowSyncState();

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
        _apiDiscoverySubscription?.Dispose();
        _syncSubscription?.Dispose();
    }

    private void OnApiDiscoveryStateChanged(ApiDiscoveryStateChanged discoveryChange)
    {
        ShowApiState();
    }

    private void OnSyncStateChanged(SyncStateChanged syncChange)
    {
        ShowSyncState();
    }

    private void OnSyncStatusTapped(object? sender, TappedEventArgs eventArgs)
    {
        _ = SyncAsync();
    }

    private async Task SyncAsync()
    {
        try
        {
            await _modSyncService.SyncAsync();
        }
        catch (Exception exception)
        {
            System.Diagnostics.Debug.WriteLine($"[{nameof(MainPage)}] Syncing failed: {exception}");
        }
    }

    private void ShowSyncState()
    {
        MainThreadGuard.ThrowIfNotOnMainThread();

        switch (_modSyncService.State)
        {
            case ModSyncState.Syncing:
                _syncStatusLabel.Text = $"Library: {_modSyncService.Message}";
                _syncStatusChip.BackgroundColor = AppColors.StatusPending;
                break;
            case ModSyncState.Synced:
                _syncStatusLabel.Text = $"Library: {_modSyncService.Message}";
                _syncStatusChip.BackgroundColor = AppColors.StatusInstalled;
                break;
            case ModSyncState.Failed:
                _syncStatusLabel.Text = $"Library: {_modSyncService.Message} (tap to retry)";
                _syncStatusChip.BackgroundColor = AppColors.StatusWarning;
                break;
            default:
                _syncStatusLabel.Text = "Library: not synced yet";
                _syncStatusChip.BackgroundColor = AppColors.StatusNotInstalled;
                break;
        }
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

    private async void OnSettingsButtonClicked(object? sender, EventArgs eventArgs)
    {
        try
        {
            await Navigation.PushAsync(_settingsPage);
        }
        catch (Exception exception)
        {
            System.Diagnostics.Debug.WriteLine($"[{nameof(MainPage)}] Opening the settings failed: {exception}");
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
