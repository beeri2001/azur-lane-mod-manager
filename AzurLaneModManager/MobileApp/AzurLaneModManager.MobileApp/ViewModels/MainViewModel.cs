using System.Windows.Input;
using AzurLaneModManager.ApiSearch.Connection;
using AzurLaneModManager.ApiSearch.Discovery;
using AzurLaneModManager.Databases;
using AzurLaneModManager.DisplayedTexts;
using AzurLaneModManager.Events;
using AzurLaneModManager.FetchableResources;
using AzurLaneModManager.MobileApp.ApiIntegration;
using AzurLaneModManager.MobileApp.ModInstall;
using AzurLaneModManager.MobileApp.ModSync;
using AzurLaneModManager.MobileApp.Services;
using AzurLaneModManager.MobileApp.ShizukuAccess.Connection;
using AzurLaneModManager.MobileApp.Theme;
using AzurLaneModManager.Mods;
using AzurLaneModManager.Mods.Data;
using AzurLaneModManager.Mods.Install;
using AzurLaneModManager.Mvvm;
using AzurLaneModManager.Ui.Services;
using AzurLaneModManager.Ui.Theme;
using AzurLaneModManager.Ui.ViewModels;
using AzurLaneModManager.Updates;

namespace AzurLaneModManager.MobileApp.ViewModels;

/// <summary>
/// The home page: a status card each for the Shizuku connection, the mod server and the library sync, and the way to the mod library, the game and the settings.
/// Searches for the Api when the app starts.
/// A job's progress is not shown here: the floating progress window shows it on every page.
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

    // A sync that ran to its end but skipped mods or missed files (ModSyncFailure.ModsSkipped, ModSyncFailure.FilesFailed) is described by its result instead.
    private static readonly Dictionary<ModSyncFailure, string> TextsBySyncFailure = new Dictionary<ModSyncFailure, string>
    {
        [ModSyncFailure.NoApiFound] = DisplayableText.Home.SyncNoApiFound,
        [ModSyncFailure.ApiUnreachable] = DisplayableText.Home.SyncApiUnreachable,
        [ModSyncFailure.ApiError] = DisplayableText.Home.SyncApiError,
        [ModSyncFailure.InvalidAnswer] = DisplayableText.Home.SyncInvalidAnswer,
        [ModSyncFailure.LocalStorageFailed] = DisplayableText.Home.SyncLocalStorageFailed,
        [ModSyncFailure.ApiCatalogUnavailable] = DisplayableText.Home.SyncApiCatalogUnavailable,
        [ModSyncFailure.PhoneCatalogRefused] = DisplayableText.Home.SyncPhoneCatalogRefused,
        [ModSyncFailure.Unexpected] = DisplayableText.Home.SyncUnexpected
    };

    // A refused catalog takes the place of the library's counts, as the line that says what is wrong with it; it was left as it is, so only the user can act.
    private static readonly Dictionary<DatabaseRefusal, string> LibraryTextsByCatalogRefusal = new Dictionary<DatabaseRefusal, string>
    {
        [DatabaseRefusal.OtherKindOfDatabase] = DisplayableText.Home.LibraryCatalogOfAnotherKind,
        [DatabaseRefusal.OlderThanMigrations] = DisplayableText.Home.LibraryCatalogTooOld,
        [DatabaseRefusal.MigratedByNewerBuild] = DisplayableText.Home.LibraryCatalogFromNewerVersion
    };

    private readonly ShizukuService _shizukuService;
    private readonly ShizukuFormLauncher _shizukuFormLauncher;
    private readonly MobileApiDiscovery _apiDiscovery;
    private readonly LocalNetworkPermissionRequester _localNetworkPermissionRequester;
    private readonly ModSyncService _modSyncService;
    private readonly FetchableResourceVersionService _fetchableResourceVersionService;
    private readonly ModCatalogStore _modCatalogStore;
    private readonly INavigationService _navigationService;
    private readonly IGameLauncher _gameLauncher;
    private readonly UpdateCardViewModel _updateCard;
    private readonly VersionRecheckService _versionRecheckService;
    private readonly TimeProvider _timeProvider;

    // A check of the found mod server that takes a while (ApiConnectionCheckChanged): shown instead of "Connected" until it ends.
    private bool _isCheckingApi;
    private readonly RelayCommand _openGameCommand;
    private bool _startupDone;
    private bool _isGameInstalled;
    private string _libraryCountsText = string.Empty;

    /// <summary>
    /// Where the Shizuku connection stands; a tap opens the Shizuku form.
    /// </summary>
    public StatusCard ShizukuCard { get; }

    /// <summary>
    /// Whether the mod server (the Api) was found, and whether a newer version is available; a tap searches for it again, or with a newer version available opens the
    ///  settings.
    /// </summary>
    public StatusCard ApiCard { get; }

    /// <summary>
    /// How the last sync of the library went; a tap syncs, also when the last sync succeeded.
    /// </summary>
    public StatusCard SyncCard { get; }

    /// <summary>
    /// The card with the mods found in the game that no library mod has, and the offer to send them to the mod server for import.
    /// </summary>
    public GameFileImportViewModel GameFileImport { get; }

    /// <summary>
    /// The card of the favourites, which installs or uninstalls them all.
    /// </summary>
    public FavouritesInstallViewModel FavouritesInstall { get; }

    /// <summary>
    /// The line on the library tile: how many mods the library has and how many are installed.
    /// Empty until it was counted.
    /// </summary>
    public string LibraryCountsText
    {
        get => _libraryCountsText;
        private set => SetProperty(ref _libraryCountsText, value);
    }

    /// <summary>
    /// Whether Azur Lane is installed, checked each time the page appears.
    /// While it is not, the game button is disabled and says so (<see cref="GameButtonText"/>).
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
    /// What the page does whenever it appears: check whether the game is installed and count the library's mods.
    /// The first time it also searches for the Api; after that it asks the Api again for its version and the latest release.
    /// </summary>
    public ICommand AppearingCommand { get; }

    /// <summary>
    /// Says when the update started before this start did not go through.
    /// </summary>
    public ICommand ReportFinishedUpdateCommand { get; }

    /// <summary>
    /// Start Azur Lane.
    /// Cannot run while the game is not installed (<see cref="IsGameInstalled"/>).
    /// </summary>
    public ICommand OpenGameCommand => _openGameCommand;

    public ICommand OpenModLibraryCommand { get; }

    public ICommand OpenSettingsCommand { get; }

    public MainViewModel(
        ShizukuService shizukuService,
        ShizukuFormLauncher shizukuFormLauncher,
        MobileApiDiscovery apiDiscovery,
        LocalNetworkPermissionRequester localNetworkPermissionRequester,
        ModSyncService modSyncService,
        FetchableResourceVersionService fetchableResourceVersionService,
        ModCatalogStore modCatalogStore,
        INavigationService navigationService,
        IGameLauncher gameLauncher,
        UpdateCardViewModel updateCard,
        VersionRecheckService versionRecheckService,
        TimeProvider timeProvider,
        MobileUpdateViewModel mobileUpdate,
        GameFileImportViewModel gameFileImport,
        FavouritesInstallViewModel favouritesInstall,
        IEventBus eventBus,
        IErrorReporter errorReporter,
        ICommandFailureHandler commandFailureHandler) : base(errorReporter, commandFailureHandler)
    {
        _shizukuService = shizukuService;
        _shizukuFormLauncher = shizukuFormLauncher;
        _apiDiscovery = apiDiscovery;
        _localNetworkPermissionRequester = localNetworkPermissionRequester;
        _modSyncService = modSyncService;
        _fetchableResourceVersionService = fetchableResourceVersionService;
        _modCatalogStore = modCatalogStore;
        _navigationService = navigationService;
        _gameLauncher = gameLauncher;
        _updateCard = updateCard;
        _versionRecheckService = versionRecheckService;
        _timeProvider = timeProvider;
        GameFileImport = gameFileImport;
        FavouritesInstall = favouritesInstall;

        _isGameInstalled = _gameLauncher.IsInstalled;
        AppearingCommand = CreateAsyncCommand(DisplayableText.Actions.Home.Start, AppearAsync);
        ReportFinishedUpdateCommand = mobileUpdate.ReportFinishedUpdateCommand;
        _openGameCommand = CreateCommand(DisplayableText.Actions.Home.OpenAzurLane, _gameLauncher.Launch, () => _isGameInstalled);
        OpenModLibraryCommand = CreateAsyncCommand(DisplayableText.Actions.Navigation.OpenModLibrary, _navigationService.PushAsync<ModListViewModel>);
        OpenSettingsCommand = CreateAsyncCommand(DisplayableText.Actions.Navigation.OpenSettings, _navigationService.PushAsync<SettingsViewModel>);

        ShizukuCard = new StatusCard(
            DisplayableText.Home.ShizukuTitle,
            CreateAsyncCommand(DisplayableText.Actions.Navigation.OpenShizukuForm, _shizukuFormLauncher.ShowAsync));
        ApiCard = new StatusCard(
            DisplayableText.Home.ApiTitle,
            CreateAsyncCommand(DisplayableText.Actions.Home.TapModServerStatus, TapApiCardAsync));
        SyncCard = new StatusCard(
            DisplayableText.Home.SyncTitle,
            CreateAsyncCommand(DisplayableText.Actions.Home.SyncLibrary, TapSyncCardAsync));

        ShowShizukuState(_shizukuService.State);
        ShowApiState(_apiDiscovery.State, _apiDiscovery.Api);
        RefreshSyncCard();

        _shizukuService.StateChanged += OnShizukuStateChanged;
        eventBus.Subscribe<ApiDiscoveryStateChanged>(OnApiDiscoveryStateChanged, EventDelivery.OnMainThread);
        eventBus.Subscribe<ApiConnectionCheckChanged>(OnApiConnectionCheckChanged, EventDelivery.OnMainThread);
        eventBus.Subscribe<SyncStateChanged>(OnSyncStateChanged, EventDelivery.OnMainThread);
        eventBus.Subscribe<ModInstallStateChanged>(OnModInstallStateChanged, EventDelivery.OnMainThread);
        eventBus.Subscribe<UpdateStatusChanged>(_ => ShowApiState(_apiDiscovery.State, _apiDiscovery.Api), EventDelivery.OnMainThread);
    }

    /// <summary>
    /// Show the sync's status again: the day of the last sync is written as today or as a date, which changes at midnight.
    /// </summary>
    public void RefreshSyncCard() =>
        ShowSyncStatus(_modSyncService.Status);

    private async Task AppearAsync()
    {
        RefreshSyncCard();

        // The game may have been installed or removed since the page last showed.
        IsGameInstalled = _gameLauncher.IsInstalled;

        // The game may have been installed, or Shizuku allowed, since the page last showed.
        if (_shizukuService.State == ShizukuState.Ready)
            GameFileImport.ScanIfNeverScanned();

        // The library is read while Android asks for the permission at the first start, so its cards do not wait for the user's answer.
        Task libraryRefresh = RefreshLibraryAsync();

        if (!_startupDone)
        {
            _startupDone = true;
            await _localNetworkPermissionRequester.RequestAsync();
            _apiDiscovery.Start();
        }
        else
        {
            _versionRecheckService.Start();
        }

        await libraryRefresh;

        async Task RefreshLibraryAsync()
        {
            await RefreshLibraryCountsAsync();
            await FavouritesInstall.RefreshAsync();
        }
    }

    // With a notice of the update check, or a mod server of another version, the settings show the update row.
    // Without the permission for the local network, it is asked for again; otherwise the mod server is searched for again.
    private async Task TapApiCardAsync()
    {
        bool hasNotice = _apiDiscovery.State == ApiDiscoveryState.Found && _updateCard.ModServerNotice is not null;
        if (hasNotice || _apiDiscovery.State == ApiDiscoveryState.OtherVersion)
        {
            _updateCard.RequestShow();
            await _navigationService.PushAsync<SettingsViewModel>();
            return;
        }

        if (_apiDiscovery.State == ApiDiscoveryState.PermissionRequired)
        {
            await _localNetworkPermissionRequester.RequestAgainAsync();
            _apiDiscovery.StartIfPermitted();
            return;
        }

        _apiDiscovery.Start();
    }

    // With no mod server found, it is searched for again: once found, the library is synced by itself.
    // An unsuccessful search shows on the mod server's card.
    private Task TapSyncCardAsync()
    {
        if (_apiDiscovery.State == ApiDiscoveryState.NotFound)
        {
            _apiDiscovery.Start();
            return Task.CompletedTask;
        }

        return SyncAsync();
    }

    // The sync hashes and copies files, which must not happen on the main thread.
    // It reports its own failures; the ships are read again too when the Api holds another version of them.
    private Task SyncAsync() =>
        Task.Run(SyncModsAndResourcesAsync);

    private Task SyncModsAndResourcesAsync() =>
        Task.WhenAll(_modSyncService.SyncAsync(), _fetchableResourceVersionService.CheckAsync());

    // The scan at the first start waits until the game's files can be reached.
    private void OnShizukuStateChanged(object? sender, EventArgs eventArgs)
    {
        ShowShizukuState(_shizukuService.State);

        if (_shizukuService.State == ShizukuState.Ready)
            GameFileImport.ScanIfNeverScanned();
    }

    private void OnApiDiscoveryStateChanged(ApiDiscoveryStateChanged discoveryChange) =>
        ShowApiState(discoveryChange.State, discoveryChange.Api);

    private void OnApiConnectionCheckChanged(ApiConnectionCheckChanged checkChange)
    {
        _isCheckingApi = checkChange.IsChecking;
        ShowApiState(_apiDiscovery.State, _apiDiscovery.Api);
    }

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
        IReadOnlyList<Mod> mods;
        try
        {
            mods = await Task.Run(GetModsAsync);
        }
        catch (DatabaseRefusedException exception)
        {
            LibraryCountsText = LibraryTextsByCatalogRefusal[exception.Refusal];
            return;
        }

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
            case ApiDiscoveryState.Found when api is not null && _isCheckingApi:
                ApiCard.Show(DisplayableText.Home.ApiChecking, api.BaseUri.Authority, AppColors.StatusPending, needsAttention: false);
                break;
            // A tap opens the settings, which say which version (and open its page) or what the ship list means.
            case ApiDiscoveryState.Found when api is not null && _updateCard.ModServerNotice is string notice:
                ApiCard.Show(DisplayableText.Home.ApiConnected, notice, AppColors.StatusWarning, needsAttention: true);
                break;
            case ApiDiscoveryState.Found when api is not null:
                ApiCard.Show(DisplayableText.Home.ApiConnected, api.BaseUri.Authority, AppColors.StatusInstalled, needsAttention: false);
                break;
            case ApiDiscoveryState.NotFound:
                ApiCard.Show(DisplayableText.Home.ApiNotFound, DisplayableText.Home.ApiNotFoundHint, AppColors.StatusWarning, needsAttention: true);
                break;
            case ApiDiscoveryState.PermissionRequired:
                ApiCard.Show(DisplayableText.Home.ApiPermissionRequired, DisplayableText.Home.ApiPermissionRequiredHint, AppColors.StatusWarning, needsAttention: true);
                break;
            case ApiDiscoveryState.OtherVersion:
                ApiCard.Show(DisplayableText.Home.ApiVersionMismatch, DisplayableText.Home.ApiVersionMismatchHint, AppColors.StatusProblem, needsAttention: true);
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
            case ModSyncState.Failed when status.Result is not null && status.Failure == ModSyncFailure.ModsSkipped:
                // It ran to its end but skipped some mods, and maybe missed some files too; a retry gets the same answer, so the hint does not offer one.
                SyncCard.Show(DisplayableText.Home.SyncModsSkipped, DisplayableText.Home.SyncModsSkippedHint(status.Result.SkippedModCount, status.Result.FailedFileCount), AppColors.StatusWarning, needsAttention: true);
                break;
            case ModSyncState.Failed when status.Result is not null:
                // It ran to its end but missed some files.
                SyncCard.Show(DisplayableText.Home.SyncFilesFailed, DisplayableText.Home.SyncFilesFailedHint(status.Result.FailedFileCount), AppColors.StatusWarning, needsAttention: true);
                break;
            case ModSyncState.Failed:
                SyncCard.Show(DisplayableText.Home.SyncFailed, DescribeFailure(status.Failure), AppColors.StatusWarning, needsAttention: true);
                break;
            // Not since the app started, but in an earlier run.
            case ModSyncState.NotStarted when _modSyncService.LastSyncTime is DateTimeOffset lastSyncTime:
                SyncCard.Show(DisplayableText.Home.SyncLastSynced, DescribeLastSync(lastSyncTime), AppColors.StatusNotInstalled, needsAttention: false);
                break;
            default:
                SyncCard.Show(DisplayableText.Home.SyncNotSynced, DisplayableText.Home.SyncNotSyncedHint, AppColors.StatusNotInstalled, needsAttention: false);
                break;
        }
    }

    private string DescribeLastSync(DateTimeOffset lastSyncTime) =>
        DisplayableText.Home.SyncLastSyncedHint(lastSyncTime.LocalDateTime, _timeProvider.GetLocalNow().DateTime);

    private static string DescribeResult(ModSyncResult result) =>
        DisplayableText.Home.SyncResult(result.ModCount, result.AddedModCount + result.ChangedModCount + result.RemovedModCount, result.DownloadedFileCount);

    // A sync finds no mod server when only one of another version answered, or without the permission for the local network.
    // It says so then, with what to do instead of a retry, which cannot help.
    private string DescribeFailure(ModSyncFailure? failure)
    {
        if (failure == ModSyncFailure.NoApiFound && _apiDiscovery.State == ApiDiscoveryState.OtherVersion)
            return DisplayableText.Home.SyncApiVersionMismatch;

        if (failure == ModSyncFailure.NoApiFound && _apiDiscovery.State == ApiDiscoveryState.PermissionRequired)
            return DisplayableText.Home.SyncApiPermissionRequired;

        string text = failure is ModSyncFailure knownFailure && TextsBySyncFailure.TryGetValue(knownFailure, out string? knownText)
            ? knownText
            : DisplayableText.Home.SyncUnexpected;
        return DisplayableText.Home.SyncFailedHint(text);
    }
}
