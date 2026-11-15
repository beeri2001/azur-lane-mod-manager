using System.Security;
using System.Windows.Input;
using AzurLaneModManager.DesktopApp.ApiIntegration.Discovery;
using AzurLaneModManager.DesktopApp.ApiIntegration.Launching;
using AzurLaneModManager.DesktopApp.ViewModels.Home;
using AzurLaneModManager.DesktopApp.ViewModels.Maintenance;
using AzurLaneModManager.DisplayedTexts;
using AzurLaneModManager.Mvvm;
using AzurLaneModManager.Ui.Services;
using AzurLaneModManager.Ui.Theme;
using AzurLaneModManager.Ui.ViewModels;
using AzurLaneModManager.WindowsStartup;

namespace AzurLaneModManager.DesktopApp.ViewModels;

/// <summary>
/// The settings.
/// Appearance: the theme.
/// The mod server: where it stands, its address, and whether it starts with Windows.
/// Library: the maintenance.
/// About: the credits.
/// </summary>
public sealed class SettingsViewModel : ViewModelBase
{
    private readonly DesktopApiDiscovery _discovery;
    private readonly ShippedApiLauncher _shippedApiLauncher;
    private readonly WindowsStartupEntry _startupEntry;
    private readonly IDialogService _dialogService;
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
    /// The library's maintenance: its row says how many leftover directories there are, and opens their page.
    /// </summary>
    public LibraryMaintenanceViewModel Maintenance { get; }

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
    /// Ask for the address of the computer that runs the Api, for an Api the search does not find.
    /// </summary>
    public ICommand EnterServerAddressCommand { get; }

    public ICommand ToggleStartWithWindowsCommand { get; }

    /// <summary>
    /// Show the works of others the app uses, with their licences.
    /// </summary>
    public ICommand OpenCreditsCommand { get; }

    public SettingsViewModel(
        ThemeService themeService,
        ModServerCardViewModel modServerCard,
        UpdateCardViewModel updateCard,
        LibraryMaintenanceViewModel maintenance,
        DesktopApiDiscovery discovery,
        ShippedApiLauncher shippedApiLauncher,
        WindowsStartupEntry startupEntry,
        IDialogService dialogService,
        INavigationService navigationService,
        IErrorReporter errorReporter,
        ICommandFailureHandler commandFailureHandler)
        : base(errorReporter, commandFailureHandler)
    {
        _discovery = discovery;
        _shippedApiLauncher = shippedApiLauncher;
        _startupEntry = startupEntry;
        _dialogService = dialogService;

        ThemeChoices = new ThemeChoices(themeService, DisplayableText.Settings.ThemeFollowWindows, errorReporter);
        ModServerCard = modServerCard.Card;
        UpdatesCard = updateCard.Card;
        Updates = updateCard;
        Maintenance = maintenance;
        AppearingCommand = CreateAsyncCommand(DisplayableText.Actions.Settings.Appear, AppearAsync);
        EnterServerAddressCommand = CreateAsyncCommand(DisplayableText.Actions.Settings.EnterServerAddress, EnterServerAddressAsync);
        ToggleStartWithWindowsCommand = CreateAsyncCommand(DisplayableText.Actions.Settings.SwitchStartWithWindows, ToggleStartWithWindowsAsync);
        OpenCreditsCommand = CreateAsyncCommand(DisplayableText.Actions.Navigation.OpenCredits, navigationService.PushAsync<CreditsViewModel>);

        Refresh();
    }

    // The connection is checked each time, so a mod server that went away (or moved to another port) is searched for again while the page shows it.
    // The maintenance reads after the check, so it does not ask a mod server that is gone; it reads again once the search finds one.
    private async Task AppearAsync()
    {
        Refresh();

        await _discovery.CheckConnectionAsync();
        await Maintenance.LoadAsync();
    }

    private void Refresh()
    {
        ShowServerAddress();
        ShowStartWithWindows();
    }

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

    private async Task EnterServerAddressAsync()
    {
        string? address = await _dialogService.PromptAsync(
            DisplayableText.Settings.ServerAddressTitle,
            DisplayableText.Settings.ServerAddressMessage,
            DisplayableText.Settings.Connect,
            DisplayableText.Common.Cancel,
            _discovery.SavedAddress ?? string.Empty,
            Keyboard.Url);

        if (address is null)
            return;

        // An empty address goes back to searching automatically.
        if (string.IsNullOrWhiteSpace(address))
        {
            await _discovery.ForgetAddressAsync();
            ShowServerAddress();
            return;
        }

        ServerAddressDetail = DisplayableText.Settings.Connecting(address.Trim());
        bool isUsed = await _discovery.UseAddressAsync(address);
        ShowServerAddress();
        if (!isUsed)
            await _dialogService.AlertAsync(DisplayableText.Settings.CouldNotConnectTitle, DisplayableText.Settings.CouldNotConnectMessage(address), DisplayableText.Common.Ok);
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
