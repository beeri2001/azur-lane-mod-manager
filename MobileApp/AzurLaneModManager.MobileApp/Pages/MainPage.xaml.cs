using AzurLaneModManager.MobileApp.Prototyping;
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
    private readonly ModListPage _modListPage;
    private readonly DebugPage _debugPage;
    private bool _startupShizukuCheckDone;

    public MainPage(ShizukuService shizukuService, IShizukuFormLauncher shizukuFormLauncher, ModListPage modListPage, DebugPage debugPage)
    {
        _shizukuService = shizukuService;
        _shizukuFormLauncher = shizukuFormLauncher;
        _modListPage = modListPage;
        _debugPage = debugPage;

        InitializeComponent();
        ShowState(_shizukuService.State);
    }

    protected override void OnAppearing()
    {
        base.OnAppearing();

        _shizukuService.StateChanged += OnShizukuStateChanged;
        ShowState(_shizukuService.State);

        if (!_startupShizukuCheckDone)
        {
            _startupShizukuCheckDone = true;
            _ = ShowShizukuFormIfUnavailableAsync();
        }
    }

    protected override void OnDisappearing()
    {
        base.OnDisappearing();

        _shizukuService.StateChanged -= OnShizukuStateChanged;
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
