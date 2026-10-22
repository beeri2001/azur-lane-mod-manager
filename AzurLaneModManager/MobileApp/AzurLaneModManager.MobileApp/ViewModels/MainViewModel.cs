using System.Windows.Input;
using AzurLaneModManager.ApiContract.Discovery;
using AzurLaneModManager.DisplayedTexts;
using AzurLaneModManager.Events;
using AzurLaneModManager.MobileApp.ApiIntegration;
using AzurLaneModManager.MobileApp.ModInstall;
using AzurLaneModManager.MobileApp.ModSync;
using AzurLaneModManager.MobileApp.ShizukuAccess.Connection;
using AzurLaneModManager.MobileApp.Theme;
using AzurLaneModManager.Mods;
using AzurLaneModManager.Mods.Data;
using AzurLaneModManager.Mvvm;
using AzurLaneModManager.Ui.Services;
using AzurLaneModManager.Ui.Theme;
using AzurLaneModManager.Ui.ViewModels;
using AzurLaneModManager.Updates;

namespace AzurLaneModManager.MobileApp.ViewModels;

/// <summary>
/// The home page: a status card each for the Shizuku connection, the mod server and the library sync, and the way to the
/// mod library, the game and the settings. Searches for the Api when the app starts. A job's progress is not shown
/// here: the floating progress window shows it on every page.
/// </summary>
public sealed class MainViewModel : ViewModelBase
{
    private static readonly Dictionary<ShizukuState, string> HintsByShizukuState = new Dictionary<ShizukuState, string>
    {
        [ShizukuState.NotInstalled] = DisplayableText.Home.ShizukuNotInstalledHint,
        [ShizukuState.NotRunning] = DisplayableText.Home.ShizukuNotRunningHint,
        [ShizukuState.PermissionRequired] = DisplayableText.Home.ShizukuPermissionRequiredHint,
        [ShizukuState.PermissionDenied] = DisplayableText.Home.ShizukuPermissionDeniedHint,
        [ShizukuState.Ready] = DisplayableText.Home.ShizukuReadyHint
    };

    // A sync that missed some files (ModSyncFailure.FilesFailed) is described by its result instead.
    private static readonly Dictionary<ModSyncFailure, string> TextsBySyncFailure = new Dictionary<ModSyncFailure, string>
    {
        [ModSyncFailure.NoApiFound] = DisplayableText.Home.SyncNoApiFound,
        [ModSyncFailure.ApiUnreachable] = DisplayableText.Home.SyncApiUnreachable,
        [ModSyncFailure.ApiError] = DisplayableText.Home.SyncApiError,
        [ModSyncFailure.InvalidAnswer] = DisplayableText.Home.SyncInvalidAnswer,
        [ModSyncFailure.LocalStorageFailed] = DisplayableText.Home.SyncLocalStorageFailed,
        [ModSyncFailure.Unexpected] = DisplayableText.Home.SyncUnexpected
    };

    private readonly ShizukuService _shizukuService;
    private readonly IShizukuFormLauncher _shizukuFormLauncher;
    private readonly MobileApiDiscovery _apiDiscovery;
    private readonly ModSyncService _modSyncService;
    private readonly ModCatalogStore _modCatalogStore;
    private readonly INavigationService _navigationService;
    private readonly IGameLauncher _gameLauncher;
    private readonly UpdateCheckService _updateCheckService;
    private readonly RelayCommand _openGameCommand;
    private bool _startupDone;
    private bool _isGameInstalled;
    private string _libraryCountsText = string.Empty;

    /// <summary>
    /// Where the Shizuku connection stands; a tap opens the Shizuku form.
    /// </summary>
    public StatusCard ShizukuCard { get; }

    /// <summary>
    /// Whether the mod server (the Api) was found; a tap searches for it again.
    /// </summary>
    public StatusCard ApiCard { get; }

    /// <summary>
    /// How the last sync of the library went; a tap syncs, also when the last sync succeeded.
    /// </summary>
    public StatusCard SyncCard { get; }

    /// <summary>
    /// The line on the library tile: how many mods the library has and how many are installed. Empty until it was counted.
    /// </summary>
    public string LibraryCountsText
    {
        get => _libraryCountsText;
        private set => SetProperty(ref _libraryCountsText, value);
    }

    /// <summary>
    /// Whether Azur Lane is installed, checked each time the page appears. While it is not, the game button is disabled and
    /// says so (<see cref="GameButtonText"/>).
    /// </summary>
    public bool IsGameInstalled
    {
        get => _isGameInstalled;
        private set
        {
            if (!SetProperty(ref _isGameInstalled, value))
                return;

            OnPropertyChanged(nameof(GameButtonText));
            _openGameCommand.RaiseCanExecuteChanged();
        }
    }

    public string GameButtonText => _isGameInstalled ? DisplayableText.Home.OpenAzurLane : DisplayableText.Home.AzurLaneNotInstalled;

    /// <summary>
    /// What the page does whenever it appears: check whether the game is installed and count the library's mods. The first
    /// time it also searches for the Api.
    /// </summary>
    public ICommand AppearingCommand { get; }

    /// <summary>
    /// Start Azur Lane. Cannot run while the game is not installed (<see cref="IsGameInstalled"/>).
    /// </summary>
    public ICommand OpenGameCommand => _openGameCommand;

    public ICommand OpenModLibraryCommand { get; }

    public ICommand OpenSettingsCommand { get; }

    public MainViewModel(
        ShizukuService shizukuService,
        IShizukuFormLauncher shizukuFormLauncher,
        MobileApiDiscovery apiDiscovery,
        ModSyncService modSyncService,
        ModCatalogStore modCatalogStore,
        INavigationService navigationService,
        IGameLauncher gameLauncher,
        UpdateCheckService updateCheckService,
        IEventBus eventBus,
        IErrorReporter errorReporter,
        ICommandFailureHandler commandFailureHandler) : base(errorReporter, commandFailureHandler)
    {
        _shizukuService = shizukuService;
        _shizukuFormLauncher = shizukuFormLauncher;
        _apiDiscovery = apiDiscovery;
        _modSyncService = modSyncService;
        _modCatalogStore = modCatalogStore;
        _navigationService = navigationService;
        _gameLauncher = gameLauncher;
        _updateCheckService = updateCheckService;

        _isGameInstalled = _gameLauncher.IsInstalled;
        AppearingCommand = CreateAsyncCommand("Starting the home page", AppearAsync);
        _openGameCommand = CreateCommand("Opening Azur Lane", _gameLauncher.Launch, () => _isGameInstalled);
        OpenModLibraryCommand = CreateAsyncCommand("Opening the mod library", _navigationService.PushAsync<ModListViewModel>);
        OpenSettingsCommand = CreateAsyncCommand("Opening the settings", _navigationService.PushAsync<SettingsViewModel>);

        ShizukuCard = new StatusCard(
            DisplayableText.Home.ShizukuTitle,
            CreateAsyncCommand("Opening the Shizuku form", _shizukuFormLauncher.ShowAsync));
        ApiCard = new StatusCard(
            DisplayableText.Home.ApiTitle,
            CreateCommand("Searching for the mod server", _apiDiscovery.Start));
        SyncCard = new StatusCard(
            DisplayableText.Home.SyncTitle,
            CreateAsyncCommand("Syncing the library", SyncAsync));

        ShowShizukuState(_shizukuService.State);
        ShowApiState(_apiDiscovery.State, _apiDiscovery.Api);
        ShowSyncStatus(_modSyncService.Status);

        _shizukuService.StateChanged += OnShizukuStateChanged;
        eventBus.Subscribe<ApiDiscoveryStateChanged>(OnApiDiscoveryStateChanged, EventDelivery.OnMainThread);
        eventBus.Subscribe<SyncStateChanged>(OnSyncStateChanged, EventDelivery.OnMainThread);
        eventBus.Subscribe<ModInstallStateChanged>(OnModInstallStateChanged, EventDelivery.OnMainThread);
        eventBus.Subscribe<UpdateStatusChanged>(_ => ShowApiState(_apiDiscovery.State, _apiDiscovery.Api), EventDelivery.OnMainThread);
    }

    private async Task AppearAsync()
    {
        // The game may have been installed or removed since the page last showed.
        IsGameInstalled = _gameLauncher.IsInstalled;

        if (!_startupDone)
        {
            _startupDone = true;
            _apiDiscovery.Start();
        }

        await RefreshLibraryCountsAsync();
    }

    // The sync hashes and copies files, which must not happen on the main thread. It reports its own failures.
    private Task SyncAsync() =>
        Task.Run(_modSyncService.SyncAsync);

    private void OnShizukuStateChanged(object? sender, EventArgs eventArgs) =>
        ShowShizukuState(_shizukuService.State);

    private void OnApiDiscoveryStateChanged(ApiDiscoveryStateChanged discoveryChange) =>
        ShowApiState(discoveryChange.State, discoveryChange.Api);

    // A sync that ended may have added or removed mods.
    private async Task OnSyncStateChanged(SyncStateChanged syncChange)
    {
        ShowSyncStatus(syncChange.Status);

        if (syncChange.Status.State is ModSyncState.Synced or ModSyncState.Failed)
            await RefreshLibraryCountsAsync();
    }

    private async Task OnModInstallStateChanged(ModInstallStateChanged change) =>
        await RefreshLibraryCountsAsync();

    // The catalog is a database, so it is read in the background.
    private async Task RefreshLibraryCountsAsync()
    {
        IReadOnlyList<Mod> mods = await Task.Run(GetModsAsync);
        int installedCount = mods.Count(mod => mod.InstallState is not null && mod.InstallState.Status == ModInstallStatus.Installed);
        LibraryCountsText = DisplayableText.Home.LibraryCounts(mods.Count, installedCount);

        Task<IReadOnlyList<Mod>> GetModsAsync() =>
            _modCatalogStore.GetModsAsync();
    }

    // Anything but ready needs the user: the card is tinted and says what a tap does.
    private void ShowShizukuState(ShizukuState state) =>
        ShizukuCard.Show(state.ToLabel(), HintsByShizukuState[state], state.ToColor(), needsAttention: state != ShizukuState.Ready);

    private void ShowApiState(ApiDiscoveryState state, DiscoveredApi? api)
    {
        switch (state)
        {
            // The settings say which version, and open its page.
            case ApiDiscoveryState.Found when api is not null && _updateCheckService.Status.State == UpdateState.NewerVersion:
                ApiCard.Show(DisplayableText.Home.ApiConnected, DisplayableText.Updates.ApiCardNewVersion, AppColors.StatusInstalled, needsAttention: false);
                break;
            case ApiDiscoveryState.Found when api is not null:
                ApiCard.Show(DisplayableText.Home.ApiConnected, api.BaseUri.Authority, AppColors.StatusInstalled, needsAttention: false);
                break;
            case ApiDiscoveryState.NotFound:
                ApiCard.Show(DisplayableText.Home.ApiNotFound, DisplayableText.Home.ApiNotFoundHint, AppColors.StatusWarning, needsAttention: true);
                break;
            case ApiDiscoveryState.OtherVersion:
                ApiCard.Show(DisplayableText.Home.ApiOtherVersion, DisplayableText.Home.ApiOtherVersionHint, AppColors.StatusProblem, needsAttention: true);
                break;
            default:
                ApiCard.Show(DisplayableText.Home.ApiSearching, DisplayableText.Home.ApiSearchingHint, AppColors.StatusPending, needsAttention: false);
                break;
        }
    }

    private void ShowSyncStatus(ModSyncStatus status)
    {
        switch (status.State)
        {
            case ModSyncState.Syncing:
                SyncCard.Show(DisplayableText.Home.SyncSyncing, DisplayableText.Home.SyncSyncingHint, AppColors.StatusPending, needsAttention: false);
                break;
            case ModSyncState.Synced when status.Result is not null:
                SyncCard.Show(DisplayableText.Home.SyncUpToDate, DescribeResult(status.Result), AppColors.StatusInstalled, needsAttention: false);
                break;
            case ModSyncState.Failed when status.Result is not null:
                // It ran to its end but missed some files.
                SyncCard.Show(DisplayableText.Home.SyncFilesFailed, DisplayableText.Home.SyncFilesFailedHint(status.Result.FailedFileCount), AppColors.StatusWarning, needsAttention: true);
                break;
            case ModSyncState.Failed:
                SyncCard.Show(DisplayableText.Home.SyncFailed, DisplayableText.Home.SyncFailedHint(DescribeFailure(status.Failure)), AppColors.StatusWarning, needsAttention: true);
                break;
            default:
                SyncCard.Show(DisplayableText.Home.SyncNotSynced, DisplayableText.Home.SyncNotSyncedHint, AppColors.StatusNotInstalled, needsAttention: false);
                break;
        }
    }

    private static string DescribeResult(ModSyncResult result) =>
        DisplayableText.Home.SyncResult(result.ModCount, result.AddedModCount + result.ChangedModCount + result.RemovedModCount, result.DownloadedFileCount);

    private static string DescribeFailure(ModSyncFailure? failure) =>
        failure is ModSyncFailure knownFailure && TextsBySyncFailure.TryGetValue(knownFailure, out string? text)
            ? text
            : DisplayableText.Home.SyncUnexpected;
}
