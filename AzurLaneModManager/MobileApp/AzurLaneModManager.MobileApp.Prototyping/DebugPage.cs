using AzurLaneModManager.AzurLaneFiles.Exceptions;
using AzurLaneModManager.MobileApp.ShizukuAccess.Connection;
using AzurLaneModManager.Ui;

namespace AzurLaneModManager.MobileApp.Prototyping;

/// <summary>
/// The old main page, kept as a home for all the debug and test buttons.
/// </summary>
public class DebugPage : ContentPage
{
    private readonly ShizukuService _shizukuService;
    private readonly IShizukuFormLauncher _shizukuFormLauncher;
    private readonly FileScanDebugService _fileScanDebugService;
    private readonly FileWriteDebugService _fileWriteDebugService;
    private readonly ModInstallDebugService _modInstallDebugService;
    private readonly ShizukuKillMidReadDebugService _shizukuKillMidReadDebugService;
    private readonly ConcurrencyDebugService _concurrencyDebugService;
    private readonly Label _shizukuStatusLabel;
    private readonly Button _shizukuSettingsButton;
    private readonly Button _sampleModsButton;
    private readonly SampleModSeeder _sampleModSeeder;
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

    public DebugPage(ShizukuService shizukuService, IShizukuFormLauncher shizukuFormLauncher, FileScanDebugService fileScanDebugService,
        FileWriteDebugService fileWriteDebugService, ModInstallDebugService modInstallDebugService,
        ShizukuKillMidReadDebugService shizukuKillMidReadDebugService, ConcurrencyDebugService concurrencyDebugService,
        SampleModSeeder sampleModSeeder)
    {
        _sampleModSeeder = sampleModSeeder;
        _shizukuService = shizukuService;
        _shizukuFormLauncher = shizukuFormLauncher;
        _fileScanDebugService = fileScanDebugService;
        _fileWriteDebugService = fileWriteDebugService;
        _modInstallDebugService = modInstallDebugService;
        _shizukuKillMidReadDebugService = shizukuKillMidReadDebugService;
        _concurrencyDebugService = concurrencyDebugService;

        _shizukuStatusLabel = new Label
        {
            FontAttributes = FontAttributes.Bold,
            FontSize = 20,
            HorizontalTextAlignment = TextAlignment.Center
        };
        _shizukuSettingsButton = new Button { Text = "Shizuku settings" };
        _shizukuSettingsButton.Clicked += OnShizukuSettingsButtonClicked;
        _sampleModsButton = new Button { Text = "Debug: add sample mods to the catalog" };
        _sampleModsButton.Clicked += OnSampleModsButtonClicked;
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

        Title = "Debug tools";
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
                        Text = "Debug tools",
                        VerticalOptions = LayoutOptions.Center
                    },
                    _shizukuStatusLabel,
                    _shizukuSettingsButton,
                    _sampleModsButton,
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

        _shizukuStatusLabel.Text = $"Shizuku: {state}";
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
        catch (AzurLaneFileAccessUnavailableException exception)
        {
            System.Diagnostics.Debug.WriteLine($"[{nameof(DebugPage)}] The {name} failed, Shizuku is unavailable: {exception}");
            _writeCheckLabel.Text = $"The {name} failed: {exception.Message}";
            await ShowShizukuFormAsync();
        }
        catch (Exception exception)
        {
            System.Diagnostics.Debug.WriteLine($"[{nameof(DebugPage)}] The {name} failed: {exception}");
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

    private async void OnSampleModsButtonClicked(object? sender, EventArgs eventArgs)
    {
        await RunDebugCheckAsync("add sample mods", _sampleModSeeder.AddSampleModsAsync);
    }

    private async void OnShizukuSettingsButtonClicked(object? sender, EventArgs eventArgs)
    {
        await ShowShizukuFormAsync();
    }

    private async Task ShowShizukuFormAsync()
    {
        try
        {
            await _shizukuFormLauncher.ShowAsync();
        }
        catch (Exception exception)
        {
            System.Diagnostics.Debug.WriteLine($"[{nameof(DebugPage)}] Opening the Shizuku form failed: {exception}");
        }
    }

}
