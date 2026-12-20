using System.Security;
using System.Windows.Input;
using AzurLaneModManager.ApiSearch.Discovery;
using AzurLaneModManager.DesktopApp.ApiIntegration.Discovery;
using AzurLaneModManager.DesktopApp.ApiIntegration.Launching;
using AzurLaneModManager.DesktopApp.ViewModels.Home;
using AzurLaneModManager.DesktopApp.ViewModels.Maintenance;
using AzurLaneModManager.DisplayedTexts;
using AzurLaneModManager.Events;
using AzurLaneModManager.Mvvm;
using AzurLaneModManager.Ui.Services;
using AzurLaneModManager.Ui.Theme;
using AzurLaneModManager.Ui.ViewModels;
using AzurLaneModManager.Updates;
using AzurLaneModManager.WindowsStartup;

namespace AzurLaneModManager.DesktopApp.ViewModels;

/// <summary>
/// The settings.
/// Appearance: the theme.
/// The mod server: where it stands (and restarting it), its address, and whether it starts with Windows.
/// Library: the maintenance.
/// About: the credits.
/// </summary>
public sealed class SettingsViewModel : ViewModelBase
{
    private readonly DesktopApiDiscovery _discovery;
    private readonly VersionRecheckService _versionRecheckService;
    private readonly ShippedApiLauncher _shippedApiLauncher;
    private readonly WindowsStartupEntry _startupEntry;
    private readonly IDialogService _dialogService;
    private bool _isRestarting;
    private bool _canRestartModServer;
    private string _serverAddressDetail = string.Empty;
    private bool _canStartWithWindows;
    private bool _startsWithWindows;
    private string _startWithWindowsDetail = string.Empty;

    public ThemeChoices ThemeChoices { get; }

    /// <summary>
    /// The mod server's status, the same as the sidebar's and the home page's.
    /// </summary>
    public StatusCard ModServerCard { get; }

    /// <summary>
    /// Whether a newer version is available, the same as the home page's card.
    /// </summary>
    public StatusCard UpdatesCard { get; }

    /// <summary>
    /// The update check's card, which also skips a newer version.
    /// </summary>
    public UpdateCardViewModel Updates { get; }

    /// <summary>
    /// The update row's button and download progress.
    /// </summary>
    public DesktopUpdateViewModel DesktopUpdate { get; }

    /// <summary>
    /// The library's maintenance: its row says how many leftover directories there are, and opens their page.
    /// </summary>
    public LibraryMaintenanceViewModel Maintenance { get; }

    /// <summary>
    /// Whether the found mod server can be restarted: it is connected, and not restarting already.
    /// </summary>
    public bool CanRestartModServer
    {
        get => _canRestartModServer;
        private set => SetProperty(ref _canRestartModServer, value);
    }

    /// <summary>
    /// The line under "Mod server address": the address the user typed in, or that there is none.
    /// </summary>
    public string ServerAddressDetail
    {
        get => _serverAddressDetail;
        private set => SetProperty(ref _serverAddressDetail, value);
    }

    /// <summary>
    /// Whether the tray program is next to the app, so it can be started with Windows.
    /// </summary>
    public bool CanStartWithWindows
    {
        get => _canStartWithWindows;
        private set => SetProperty(ref _canStartWithWindows, value);
    }

    /// <summary>
    /// Whether Windows starts the tray program when the user signs in.
    /// </summary>
    public bool StartsWithWindows
    {
        get => _startsWithWindows;
        private set => SetProperty(ref _startsWithWindows, value);
    }

    public string StartWithWindowsDetail
    {
        get => _startWithWindowsDetail;
        private set => SetProperty(ref _startWithWindowsDetail, value);
    }

    /// <summary>
    /// Read again what can change outside the page: the tray program's menu also switches starting with Windows, and the mod server's library gets or loses leftover
    ///  directories.
    /// </summary>
    public ICommand AppearingCommand { get; }

    /// <summary>
    /// The address of the computer that runs the Api, typed in the row, for an Api the search does not find.
    /// </summary>
    public InlineValueEntry ServerAddressEntry { get; }

    /// <summary>
    /// Restart the found mod server, which reads its settings again, and find it again afterwards.
    /// </summary>
    public ICommand RestartModServerCommand { get; }

    public ICommand ToggleStartWithWindowsCommand { get; }

    /// <summary>
    /// Show the works of others the app uses, with their licences.
    /// </summary>
    public ICommand OpenCreditsCommand { get; }

    public SettingsViewModel(
        ThemeService themeService,
        ModServerCardViewModel modServerCard,
        UpdateCardViewModel updateCard,
        DesktopUpdateViewModel desktopUpdate,
        LibraryMaintenanceViewModel maintenance,
        DesktopApiDiscovery discovery,
        VersionRecheckService versionRecheckService,
        ApiRestarter restarter,
        ShippedApiLauncher shippedApiLauncher,
        WindowsStartupEntry startupEntry,
        IDialogService dialogService,
        INavigationService navigationService,
        IEventBus eventBus,
        IErrorReporter errorReporter,
        ICommandFailureHandler commandFailureHandler)
        : base(errorReporter, commandFailureHandler)
    {
        _discovery = discovery;
        _versionRecheckService = versionRecheckService;
        _shippedApiLauncher = shippedApiLauncher;
        _startupEntry = startupEntry;
        _dialogService = dialogService;

        ThemeChoices = new ThemeChoices(themeService, DisplayableText.Settings.ThemeFollowWindows, errorReporter);
        ModServerCard = modServerCard.Card;
        UpdatesCard = updateCard.Card;
        Updates = updateCard;
        DesktopUpdate = desktopUpdate;
        Maintenance = maintenance;
        AppearingCommand = CreateAsyncCommand(DisplayableText.Actions.Settings.Appear, AppearAsync);
        ServerAddressEntry = new InlineValueEntry(
            DisplayableText.Actions.Settings.EnterServerAddress,
            ReadServerAddress,
            UseServerAddressAsync,
            errorReporter,
            commandFailureHandler);
        RestartModServerCommand = CreateAsyncCommand(DisplayableText.Actions.Settings.RestartModServer, restarter.RestartAsync);
        ToggleStartWithWindowsCommand = CreateAsyncCommand(DisplayableText.Actions.Settings.SwitchStartWithWindows, ToggleStartWithWindowsAsync);
        OpenCreditsCommand = CreateAsyncCommand(DisplayableText.Actions.Navigation.OpenCredits, navigationService.PushAsync<CreditsViewModel>);

        eventBus.Subscribe<ApiDiscoveryStateChanged>(_ => ShowRestart(), EventDelivery.OnMainThread);
        eventBus.Subscribe<ApiRestartChanged>(OnApiRestartChanged, EventDelivery.OnMainThread);
        Refresh();
        ShowRestart();
    }

    // The connection is checked each time, so a mod server that went away (or moved to another port) is searched for again while the page shows it.
    // The maintenance reads after the check, so it does not ask a mod server that is gone; it reads again once the search finds one.
    // It does not wait for the version and the latest release, which the mod server may have to ask GitHub for first.
    private async Task AppearAsync()
    {
        Refresh();

        await _discovery.CheckConnectionAsync();
        _versionRecheckService.Start();
        await Maintenance.LoadAsync();
    }

    private void Refresh()
    {
        ShowServerAddress();
        ShowStartWithWindows();
    }

    private void OnApiRestartChanged(ApiRestartChanged restartChange)
    {
        _isRestarting = restartChange.RestartingBaseUri is not null;
        ShowRestart();
    }

    private void ShowRestart() =>
        CanRestartModServer = _discovery.State == ApiDiscoveryState.Found && !_isRestarting;

    private void ShowServerAddress() =>
        ServerAddressDetail = _discovery.SavedBaseUri?.Authority ?? DisplayableText.Desktop.ServerAddressNotEntered;

    private void ShowStartWithWindows()
    {
        CanStartWithWindows = _shippedApiLauncher.IsShipped;
        StartsWithWindows = CanStartWithWindows && _startupEntry.IsRegistered();
        StartWithWindowsDetail = CanStartWithWindows
            ? DisplayableText.Desktop.StartWithWindowsHint
            : DisplayableText.Desktop.StartWithWindowsNotShipped;
    }

    private string ReadServerAddress() =>
        _discovery.SavedAddress ?? string.Empty;

    // An empty address goes back to searching automatically.
    private async Task<string?> UseServerAddressAsync(string entered)
    {
        string address = entered.Trim();
        if (address.Length == 0)
        {
            await _discovery.ForgetAddressAsync();
            ShowServerAddress();
            return null;
        }

        ServerAddressDetail = DisplayableText.Settings.Connecting(address);
        bool isUsed = await _discovery.UseAddressAsync(address);
        ShowServerAddress();

        return isUsed ? null : DisplayableText.Settings.CouldNotConnect(address);
    }

    // The entry starts the tray program from where it was packed; without it there, nothing is switched.
    private async Task ToggleStartWithWindowsAsync()
    {
        if (!_shippedApiLauncher.IsShipped)
            return;

        try
        {
            if (_startupEntry.IsRegistered())
                _startupEntry.Unregister();
            else
                _startupEntry.Register();
        }
        catch (Exception exception) when (exception is UnauthorizedAccessException or SecurityException)
        {
            await _dialogService.AlertAsync(DisplayableText.Desktop.StartWithWindowsNotChangedTitle, DisplayableText.Desktop.StartWithWindowsNotChangedMessage, DisplayableText.Common.Ok);
        }

        ShowStartWithWindows();
    }
}
