using System.Windows.Input;
using AzurLaneModManager.ApiContract.Discovery;
using AzurLaneModManager.Events;
using AzurLaneModManager.MobileApp.ApiIntegration;
using AzurLaneModManager.MobileApp.ModInstall;
using AzurLaneModManager.MobileApp.ModSync;
using AzurLaneModManager.MobileApp.Services;
using AzurLaneModManager.MobileApp.ShizukuAccess.Connection;
using AzurLaneModManager.MobileApp.Theme;
using AzurLaneModManager.Mvvm;
using AzurLaneModManager.Progress;
using AzurLaneModManager.Ui.Services;
using AzurLaneModManager.Ui.Theme;

namespace AzurLaneModManager.MobileApp.ViewModels;

/// <summary>
/// The home page: where the Shizuku connection, the mod server and the library sync stand, and the way to every other
/// page. Searches for the Api when the app starts and opens the Shizuku form when Shizuku is not available.
/// </summary>
public sealed class MainViewModel : ViewModelBase
{
    // A sync that missed some files (ModSyncFailure.FilesFailed) is described by its result instead.
    private static readonly Dictionary<ModSyncFailure, string> TextsBySyncFailure = new Dictionary<ModSyncFailure, string>
    {
        [ModSyncFailure.NoApiFound] = "No mod server found yet",
        [ModSyncFailure.ApiUnreachable] = "Sync failed: the mod server did not answer",
        [ModSyncFailure.ApiError] = "Sync failed: the mod server reported an error",
        [ModSyncFailure.InvalidAnswer] = "Sync failed: the mod server's answer could not be read",
        [ModSyncFailure.LocalStorageFailed] = "Sync failed: could not save on this phone",
        [ModSyncFailure.Unexpected] = "Sync failed: something went wrong"
    };

    private readonly ShizukuService _shizukuService;
    private readonly IShizukuFormLauncher _shizukuFormLauncher;
    private readonly ApiDiscoveryService _apiDiscoveryService;
    private readonly ModSyncService _modSyncService;
    private readonly IProgressService _progressService;
    private readonly ProgressRefreshThrottle _progressRefreshThrottle;
    private readonly INavigationService _navigationService;
    private readonly IDialogService _dialogService;
    private readonly IGameLauncher _gameLauncher;
    private bool _startupDone;
    private bool _isGameInstalled;
    private string _shizukuStatusText = string.Empty;
    private Color _shizukuStatusColor = AppColors.StatusNotInstalled;
    private string _apiStatusText = string.Empty;
    private Color _apiStatusColor = AppColors.StatusPending;
    private string _syncStatusText = string.Empty;
    private Color _syncStatusColor = AppColors.StatusNotInstalled;

    public string ShizukuStatusText
    {
        get => _shizukuStatusText;
        private set => SetProperty(ref _shizukuStatusText, value);
    }

    public Color ShizukuStatusColor
    {
        get => _shizukuStatusColor;
        private set => SetProperty(ref _shizukuStatusColor, value);
    }

    public string ApiStatusText
    {
        get => _apiStatusText;
        private set => SetProperty(ref _apiStatusText, value);
    }

    public Color ApiStatusColor
    {
        get => _apiStatusColor;
        private set => SetProperty(ref _apiStatusColor, value);
    }

    public string SyncStatusText
    {
        get => _syncStatusText;
        private set => SetProperty(ref _syncStatusText, value);
    }

    public Color SyncStatusColor
    {
        get => _syncStatusColor;
        private set => SetProperty(ref _syncStatusColor, value);
    }

    /// <summary>
    /// Whether Azur Lane is installed, checked each time the page appears. While it is, the page shows the "Open Azur Lane"
    /// button; while it is not, a chip that says so takes the button's place (<see cref="IsGameNotInstalled"/>).
    /// </summary>
    public bool IsGameInstalled
    {
        get => _isGameInstalled;
        private set
        {
            if (SetProperty(ref _isGameInstalled, value))
                OnPropertyChanged(nameof(IsGameNotInstalled));
        }
    }

    public bool IsGameNotInstalled => !_isGameInstalled;

    /// <summary>
    /// What the page does whenever it appears: check whether the game is installed. The first time it also searches for the
    /// Api, and opens the Shizuku form when Shizuku is not available.
    /// </summary>
    public ICommand AppearingCommand { get; }

    /// <summary>
    /// Start Azur Lane. The button is only shown while the game is installed (<see cref="IsGameInstalled"/>).
    /// </summary>
    public ICommand OpenGameCommand { get; }

    /// <summary>
    /// Search for the Api again (tapping the mod server chip).
    /// </summary>
    public ICommand SearchApiCommand { get; }

    /// <summary>
    /// Sync the library with the Api (tapping the library chip).
    /// </summary>
    public ICommand SyncCommand { get; }

    public ICommand OpenModLibraryCommand { get; }

    /// <summary>
    /// Ask for the address of the computer that runs the Api, for networks where the automatic search cannot work.
    /// </summary>
    public ICommand EnterServerAddressCommand { get; }

    public ICommand OpenShizukuFormCommand { get; }

    public ICommand OpenSettingsCommand { get; }

    public MainViewModel(
        ShizukuService shizukuService,
        IShizukuFormLauncher shizukuFormLauncher,
        ApiDiscoveryService apiDiscoveryService,
        ModSyncService modSyncService,
        IProgressService progressService,
        INavigationService navigationService,
        IDialogService dialogService,
        IGameLauncher gameLauncher,
        IEventBus eventBus,
        IErrorReporter errorReporter) : base(errorReporter)
    {
        _shizukuService = shizukuService;
        _shizukuFormLauncher = shizukuFormLauncher;
        _apiDiscoveryService = apiDiscoveryService;
        _modSyncService = modSyncService;
        _progressService = progressService;
        _navigationService = navigationService;
        _dialogService = dialogService;
        _gameLauncher = gameLauncher;
        _isGameInstalled = _gameLauncher.IsInstalled;

        AppearingCommand = CreateAsyncCommand("Starting the home page", AppearAsync);
        OpenGameCommand = CreateCommand("Opening Azur Lane", _gameLauncher.Launch);
        SearchApiCommand = CreateCommand("Searching for the mod server", _apiDiscoveryService.Start);
        SyncCommand = CreateAsyncCommand("Syncing the library", SyncAsync);
        OpenModLibraryCommand = CreateAsyncCommand("Opening the mod library", _navigationService.PushAsync<ModListViewModel>);
        EnterServerAddressCommand = CreateAsyncCommand("Entering the server address", EnterServerAddressAsync);
        OpenShizukuFormCommand = CreateAsyncCommand("Opening the Shizuku form", _shizukuFormLauncher.ShowAsync);
        OpenSettingsCommand = CreateAsyncCommand("Opening the settings", _navigationService.PushAsync<SettingsViewModel>);

        ShowShizukuState(_shizukuService.State);
        ShowApiState(_apiDiscoveryService.State, _apiDiscoveryService.Api);
        ShowSyncStatus(_modSyncService.Status);

        _shizukuService.StateChanged += OnShizukuStateChanged;
        eventBus.Subscribe<ApiDiscoveryStateChanged>(OnApiDiscoveryStateChanged, EventDelivery.OnMainThread);
        eventBus.Subscribe<SyncStateChanged>(OnSyncStateChanged, EventDelivery.OnMainThread);
        // The view model lives as long as the app, like its subscriptions, so the throttle is never disposed.
        _progressRefreshThrottle = new ProgressRefreshThrottle(eventBus, MainThread.BeginInvokeOnMainThread, RefreshSyncProgress, errorReporter);
    }

    private async Task AppearAsync()
    {
        // The game may have been installed or removed since the page last showed.
        IsGameInstalled = _gameLauncher.IsInstalled;

        if (_startupDone)
            return;

        _startupDone = true;
        _apiDiscoveryService.Start();
        await _shizukuFormLauncher.ShowIfUnavailableAsync();
    }

    // The sync hashes and copies files, which must not happen on the main thread. It reports its own failures.
    private Task SyncAsync() =>
        Task.Run(_modSyncService.SyncAsync);

    private async Task EnterServerAddressAsync()
    {
        string? address = await _dialogService.PromptAsync(
            "Mod server",
            "The address of the computer that runs the Api, for example 192.168.1.20 (add the port when it is not the default one: 192.168.1.20:6000)",
            "Connect",
            "Cancel",
            _apiDiscoveryService.SavedAddress ?? string.Empty,
            Keyboard.Url);

        if (address is null)
            return;

        if (!await _apiDiscoveryService.UseAddressAsync(address))
            await _dialogService.AlertAsync("Could not connect", $"Nothing at '{address}' answered like the mod server. Check the address, that the Api is running, and that the firewall allows it.", "OK");
    }

    private void OnShizukuStateChanged(object? sender, EventArgs eventArgs) =>
        ShowShizukuState(_shizukuService.State);

    private void OnApiDiscoveryStateChanged(ApiDiscoveryStateChanged discoveryChange) =>
        ShowApiState(discoveryChange.State, discoveryChange.Api);

    private void OnSyncStateChanged(SyncStateChanged syncChange) =>
        ShowSyncStatus(syncChange.Status);

    // A refresh can run after the sync ended; then the text of the status it ended with stays.
    private void RefreshSyncProgress()
    {
        ModSyncStatus status = _modSyncService.Status;
        if (status.State == ModSyncState.Syncing)
            ShowSyncStatus(status);
    }

    private void ShowShizukuState(ShizukuState state)
    {
        ShizukuStatusText = $"Shizuku: {state}";
        ShizukuStatusColor = state.ToColor();
    }

    private void ShowApiState(ApiDiscoveryState state, DiscoveredApi? api)
    {
        switch (state)
        {
            case ApiDiscoveryState.Found when api is not null:
                ApiStatusText = $"Mod server: found at {api.BaseUri.Host}";
                ApiStatusColor = AppColors.StatusInstalled;
                break;
            case ApiDiscoveryState.NotFound:
                ApiStatusText = "Mod server: not found (tap to search again)";
                ApiStatusColor = AppColors.StatusWarning;
                break;
            default:
                ApiStatusText = "Mod server: searching...";
                ApiStatusColor = AppColors.StatusPending;
                break;
        }
    }

    private void ShowSyncStatus(ModSyncStatus status)
    {
        switch (status.State)
        {
            case ModSyncState.Syncing:
                SyncStatusText = DescribeSyncProgress();
                SyncStatusColor = AppColors.StatusPending;
                break;
            case ModSyncState.Synced when status.Result is not null:
                SyncStatusText = $"Library: {DescribeResult(status.Result)}";
                SyncStatusColor = AppColors.StatusInstalled;
                break;
            case ModSyncState.Failed:
                SyncStatusText = $"Library: {DescribeFailure(status)} (tap to retry)";
                SyncStatusColor = AppColors.StatusWarning;
                break;
            default:
                SyncStatusText = "Library: not synced yet";
                SyncStatusColor = AppColors.StatusNotInstalled;
                break;
        }
    }

    // The count of files shows once the first download is done.
    private string DescribeSyncProgress()
    {
        IEnumerable<ProgressSnapshot> query =
            from operation in _progressService.GetOperations()
            where operation.Kind is ModSyncProgressKind.Sync
            from nestedGroup in operation.Groups
            where nestedGroup.Kind is ModSyncProgressKind.Downloads
            select nestedGroup;

        ProgressSnapshot? downloads = query.FirstOrDefault();
        if (downloads is not null && downloads.DoneCount > 0)
            return $"Library: Syncing... {downloads.DoneCount} of {downloads.TotalCount} files";

        return "Library: Syncing...";
    }

    private static string DescribeResult(ModSyncResult result) =>
        $"Synced {result.ModCount} mods ({result.AddedModCount} new, {result.ChangedModCount} changed, {result.RemovedModCount} removed, {result.DownloadedFileCount} files downloaded)";

    // A sync that ran to its end but missed some files still says what it did.
    private static string DescribeFailure(ModSyncStatus status)
    {
        if (status.Result is not null)
            return $"{DescribeResult(status.Result)}, {status.Result.FailedFileCount} files failed";

        if (status.Failure is ModSyncFailure failure && TextsBySyncFailure.TryGetValue(failure, out string? text))
            return text;

        return TextsBySyncFailure[ModSyncFailure.Unexpected];
    }
}
