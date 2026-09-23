using AzurLaneModManager.MobileApp.Prototyping;
using AzurLaneModManager.MobileApp.Services;
using AzurLaneModManager.MobileApp.ShizukuAccess.Connection;

namespace AzurLaneModManager.MobileApp.Pages;

public class MainPage : ContentPage
{
    private readonly ShizukuService _shizukuService;
    private readonly FileScanDebugService _fileScanDebugService;
    private readonly FileWriteDebugService _fileWriteDebugService;
    private readonly ModInstallDebugService _modInstallDebugService;
    private readonly ShizukuKillMidReadDebugService _shizukuKillMidReadDebugService;
    private readonly ConcurrencyDebugService _concurrencyDebugService;
    private readonly Label _statusLabel;
    private readonly Label _detailLabel;
    private readonly Button _actionButton;
    private readonly Label _scanLabel;
    private readonly Button _writeCheckButton;
    private readonly Button _extraChecksButton;
    private readonly Button _modInstallButton;
    private readonly Button _modDeleteButton;
    private readonly Button _slowReadButton;
    private readonly Button _concurrentReadsButton;
    private readonly Button _concurrentWritesButton;
    private readonly Button _concurrentWriteAndDeleteButton;
    private readonly Label _writeCheckLabel;

    public MainPage(ShizukuService shizukuService, FileScanDebugService fileScanDebugService, FileWriteDebugService fileWriteDebugService,
        ModInstallDebugService modInstallDebugService, ShizukuKillMidReadDebugService shizukuKillMidReadDebugService, ConcurrencyDebugService concurrencyDebugService)
    {
        _shizukuService = shizukuService;
        _fileScanDebugService = fileScanDebugService;
        _fileWriteDebugService = fileWriteDebugService;
        _modInstallDebugService = modInstallDebugService;
        _shizukuKillMidReadDebugService = shizukuKillMidReadDebugService;
        _concurrencyDebugService = concurrencyDebugService;

        _statusLabel = new Label
        {
            FontAttributes = FontAttributes.Bold,
            FontSize = 20,
            HorizontalTextAlignment = TextAlignment.Center
        };
        _detailLabel = new Label { HorizontalTextAlignment = TextAlignment.Center };
        _actionButton = new Button();
        _actionButton.Clicked += OnActionButtonClicked;
        _scanLabel = new Label();
        _writeCheckButton = new Button { Text = "Debug: run write check" };
        _writeCheckButton.Clicked += OnWriteCheckButtonClicked;
        _extraChecksButton = new Button { Text = "Debug: run extra checks" };
        _extraChecksButton.Clicked += OnExtraChecksButtonClicked;
        _modInstallButton = new Button { Text = "Debug: install test mod" };
        _modInstallButton.Clicked += OnModInstallButtonClicked;
        _modDeleteButton = new Button { Text = "Debug: delete test mod target" };
        _modDeleteButton.Clicked += OnModDeleteButtonClicked;
        _slowReadButton = new Button { Text = "Debug: slow read (kill Shizuku mid-transfer)" };
        _slowReadButton.Clicked += OnSlowReadButtonClicked;
        _concurrentReadsButton = new Button { Text = "Debug: concurrent reads" };
        _concurrentReadsButton.Clicked += OnConcurrentReadsButtonClicked;
        _concurrentWritesButton = new Button { Text = "Debug: concurrent writes" };
        _concurrentWritesButton.Clicked += OnConcurrentWritesButtonClicked;
        _concurrentWriteAndDeleteButton = new Button { Text = "Debug: concurrent write + delete (same path)" };
        _concurrentWriteAndDeleteButton.Clicked += OnConcurrentWriteAndDeleteButtonClicked;
        _writeCheckLabel = new Label();

        Title = "AzurLaneModManager.MobileApp";
        // A plain VerticalStackLayout stopped fitting the screen once enough debug buttons were added; wrapped
        // in a ScrollView so everything below the fold, including the result label, stays reachable.
        Content = new ScrollView
        {
            Content = new VerticalStackLayout
            {
                Padding = 24,
                Spacing = 16,
                Children =
                {
                    new Label
                    {
                        HorizontalOptions = LayoutOptions.Center,
                        Text = "Azur Lane Mod Manager Mobile App",
                        VerticalOptions = LayoutOptions.Center
                    },
                    _statusLabel,
                    _detailLabel,
                    _actionButton,
                    _scanLabel,
                    _writeCheckButton,
                    _extraChecksButton,
                    _modInstallButton,
                    _modDeleteButton,
                    _slowReadButton,
                    _concurrentReadsButton,
                    _concurrentWritesButton,
                    _concurrentWriteAndDeleteButton,
                    _writeCheckLabel
                }
            }
        };

        ShowState(_shizukuService.State);
        ShowScanSummary();
    }

    protected override void OnAppearing()
    {
        base.OnAppearing();

        _shizukuService.StateChanged += OnShizukuStateChanged;
        _fileScanDebugService.ScanStateChanged += OnScanStateChanged;
        ShowState(_shizukuService.State);
        ShowScanSummary();
    }

    protected override void OnDisappearing()
    {
        base.OnDisappearing();

        _shizukuService.StateChanged -= OnShizukuStateChanged;
        _fileScanDebugService.ScanStateChanged -= OnScanStateChanged;
    }

    private void OnShizukuStateChanged(object? sender, EventArgs eventArgs)
    {
        ShowState(_shizukuService.State);
    }

    private void OnScanStateChanged(object? sender, EventArgs eventArgs)
    {
        MainThread.BeginInvokeOnMainThread(ShowScanSummary);
    }

    private void ShowScanSummary()
    {
        MainThreadGuard.ThrowIfNotOnMainThread();

        _scanLabel.Text = _fileScanDebugService.GetSummary();
    }

    private void ShowState(ShizukuState state)
    {
        MainThreadGuard.ThrowIfNotOnMainThread();

        (string status, string detail, string? actionText) = state switch
        {
            ShizukuState.NotInstalled => (
                "Shizuku is not installed",
                "This app needs Shizuku to read the game's files.",
                "Get Shizuku"),
            ShizukuState.NotRunning => (
                "Shizuku is not running",
                "Open Shizuku and tap Start, then come back here.",
                "Open Shizuku"),
            ShizukuState.PermissionRequired => (
                "Permission needed",
                "Allow this app in Shizuku so it can read the game's files.",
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
        _detailLabel.Text = detail;
        _actionButton.Text = actionText;
        _actionButton.IsVisible = actionText is not null;
        _writeCheckButton.IsVisible = state == ShizukuState.Ready;
        _extraChecksButton.IsVisible = state == ShizukuState.Ready;
        _modInstallButton.IsVisible = state == ShizukuState.Ready;
        _modDeleteButton.IsVisible = state == ShizukuState.Ready;
        _slowReadButton.IsVisible = state == ShizukuState.Ready;
        _concurrentReadsButton.IsVisible = state == ShizukuState.Ready;
        _concurrentWritesButton.IsVisible = state == ShizukuState.Ready;
        _concurrentWriteAndDeleteButton.IsVisible = state == ShizukuState.Ready;
    }

    private async void OnWriteCheckButtonClicked(object? sender, EventArgs eventArgs)
    {
        await RunDebugCheckAsync("write check", _fileWriteDebugService.RunAsync);
    }

    private async void OnExtraChecksButtonClicked(object? sender, EventArgs eventArgs)
    {
        await RunDebugCheckAsync("extra checks", _fileWriteDebugService.RunExtraChecksAsync);
    }

    private async void OnModInstallButtonClicked(object? sender, EventArgs eventArgs)
    {
        await RunDebugCheckAsync("mod install test", _modInstallDebugService.RunAsync);
    }

    private async void OnModDeleteButtonClicked(object? sender, EventArgs eventArgs)
    {
        await RunDebugCheckAsync("mod delete test", _modInstallDebugService.DeleteTargetAsync);
    }

    private async void OnSlowReadButtonClicked(object? sender, EventArgs eventArgs)
    {
        await RunDebugCheckAsync("slow read", _shizukuKillMidReadDebugService.RunAsync);
    }

    private async void OnConcurrentReadsButtonClicked(object? sender, EventArgs eventArgs)
    {
        await RunDebugCheckAsync("concurrent reads", _concurrencyDebugService.RunConcurrentReadsAsync);
    }

    private async void OnConcurrentWritesButtonClicked(object? sender, EventArgs eventArgs)
    {
        await RunDebugCheckAsync("concurrent writes", _concurrencyDebugService.RunConcurrentWritesAsync);
    }

    private async void OnConcurrentWriteAndDeleteButtonClicked(object? sender, EventArgs eventArgs)
    {
        await RunDebugCheckAsync("concurrent write + delete", _concurrencyDebugService.RunConcurrentWriteAndDeleteAsync);
    }

    private async Task RunDebugCheckAsync(string name, Func<Task<string>> check)
    {
        _writeCheckButton.IsEnabled = false;
        _extraChecksButton.IsEnabled = false;
        _modInstallButton.IsEnabled = false;
        _modDeleteButton.IsEnabled = false;
        _slowReadButton.IsEnabled = false;
        _concurrentReadsButton.IsEnabled = false;
        _concurrentWritesButton.IsEnabled = false;
        _concurrentWriteAndDeleteButton.IsEnabled = false;
        _writeCheckLabel.Text = $"Running the {name}...";

        try
        {
            _writeCheckLabel.Text = await Task.Run(check);
        }
        catch (Exception exception)
        {
            System.Diagnostics.Debug.WriteLine($"[{nameof(MainPage)}] The {name} failed: {exception}");
            _writeCheckLabel.Text = $"The {name} failed: {exception.Message}";
        }
        finally
        {
            _writeCheckButton.IsEnabled = true;
            _extraChecksButton.IsEnabled = true;
            _modInstallButton.IsEnabled = true;
            _modDeleteButton.IsEnabled = true;
            _slowReadButton.IsEnabled = true;
            _concurrentReadsButton.IsEnabled = true;
            _concurrentWritesButton.IsEnabled = true;
            _concurrentWriteAndDeleteButton.IsEnabled = true;
        }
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
            System.Diagnostics.Debug.WriteLine($"[{nameof(MainPage)}] Shizuku action failed: {exception}");
        }
    }
}
