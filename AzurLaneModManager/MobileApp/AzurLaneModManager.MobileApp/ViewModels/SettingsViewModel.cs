using System.Windows.Input;
using AzurLaneModManager.ApiContract.Discovery;
using AzurLaneModManager.DisplayedTexts;
using AzurLaneModManager.Events;
using AzurLaneModManager.MobileApp.ApiIntegration;
using AzurLaneModManager.MobileApp.ShizukuAccess.Connection;
using AzurLaneModManager.MobileApp.Theme;
using AzurLaneModManager.Mvvm;
using AzurLaneModManager.Ui.Services;
using AzurLaneModManager.Ui.Theme;

namespace AzurLaneModManager.MobileApp.ViewModels;

/// <summary>
/// The settings. Appearance: the theme, offered as choices with the current one selected. Connections: the mod server's
/// address and Shizuku, each with where it stands now under it.
/// </summary>
public sealed class SettingsViewModel : ViewModelBase
{
    private readonly ThemeService _themeService;
    private readonly ApiDiscoveryService _apiDiscoveryService;
    private readonly ShizukuService _shizukuService;
    private readonly IDialogService _dialogService;
    private string _serverAddressDetail = string.Empty;
    private string _shizukuDetail = string.Empty;

    /// <summary>
    /// Follow the phone, light and dark, in that order. Tapping one runs its <see cref="FilterChip.SelectCommand"/>.
    /// </summary>
    public IList<FilterChip> ThemeChips { get; }

    /// <summary>
    /// The line under "Mod server address": where the server was found, or that it is being searched for or was not found.
    /// </summary>
    public string ServerAddressDetail
    {
        get => _serverAddressDetail;
        private set => SetProperty(ref _serverAddressDetail, value);
    }

    /// <summary>
    /// The line under "Shizuku": the state of the connection, for example "Not running".
    /// </summary>
    public string ShizukuDetail
    {
        get => _shizukuDetail;
        private set => SetProperty(ref _shizukuDetail, value);
    }

    /// <summary>
    /// Ask for the address of the computer that runs the Api, for networks where the automatic search cannot work.
    /// </summary>
    public ICommand EnterServerAddressCommand { get; }

    public ICommand OpenShizukuFormCommand { get; }

    public SettingsViewModel(
        ThemeService themeService,
        ApiDiscoveryService apiDiscoveryService,
        ShizukuService shizukuService,
        IShizukuFormLauncher shizukuFormLauncher,
        IDialogService dialogService,
        IEventBus eventBus,
        IErrorReporter errorReporter) : base(errorReporter)
    {
        _themeService = themeService;
        _apiDiscoveryService = apiDiscoveryService;
        _shizukuService = shizukuService;
        _dialogService = dialogService;

        EnterServerAddressCommand = CreateAsyncCommand("Entering the server address", EnterServerAddressAsync);
        OpenShizukuFormCommand = CreateAsyncCommand("Opening the Shizuku form", shizukuFormLauncher.ShowAsync);
        RelayCommand selectThemeCommand = CreateCommand<FilterChip>("Choosing the theme", SelectTheme);
        ThemeChips =
        [
            new FilterChip(DisplayableText.Settings.ThemeFollowPhone, ThemeChoice.System, AppColors.FilterAll, selectThemeCommand),
            new FilterChip(DisplayableText.Settings.ThemeLight, ThemeChoice.Light, AppColors.ThemeLight, selectThemeCommand),
            new FilterChip(DisplayableText.Settings.ThemeDark, ThemeChoice.Dark, AppColors.ThemeDark, selectThemeCommand)
        ];

        ShowChoice(_themeService.Choice);
        ShowApiState(_apiDiscoveryService.State, _apiDiscoveryService.Api);
        ShowShizukuState();

        _shizukuService.StateChanged += OnShizukuStateChanged;
        eventBus.Subscribe<ApiDiscoveryStateChanged>(OnApiDiscoveryStateChanged, EventDelivery.OnMainThread);
    }

    // The user tapped a theme: it is remembered and applied at once.
    private void SelectTheme(FilterChip chip)
    {
        if (chip.Value is not ThemeChoice choice)
            return;

        _themeService.Choose(choice);
        ShowChoice(choice);
    }

    private void ShowChoice(ThemeChoice choice)
    {
        foreach (FilterChip chip in ThemeChips)
            chip.IsSelected = chip.Value is ThemeChoice chipChoice && chipChoice == choice;
    }

    private void OnApiDiscoveryStateChanged(ApiDiscoveryStateChanged discoveryChange) =>
        ShowApiState(discoveryChange.State, discoveryChange.Api);

    private void OnShizukuStateChanged(object? sender, EventArgs eventArgs) =>
        ShowShizukuState();

    private void ShowApiState(ApiDiscoveryState state, DiscoveredApi? api)
    {
        if (state == ApiDiscoveryState.Found && api is not null)
            ServerAddressDetail = DescribeFoundServer(api.BaseUri);
        else if (state == ApiDiscoveryState.NotFound)
            ServerAddressDetail = DisplayableText.Settings.ServerNotFound;
        else
            ServerAddressDetail = DisplayableText.Settings.ServerSearching;
    }

    // The server counts as entered by hand when it is at the address the user typed in, however this search reached it.
    private string DescribeFoundServer(Uri baseUri)
    {
        bool isEnteredAddress = Uri.TryCreate(_apiDiscoveryService.SavedAddress, UriKind.Absolute, out Uri? savedUri) && savedUri == baseUri;

        return isEnteredAddress
            ? DisplayableText.Settings.ServerAtEnteredAddress(baseUri.Authority)
            : DisplayableText.Settings.ServerFoundAutomatically(baseUri.Authority);
    }

    private void ShowShizukuState() =>
        ShizukuDetail = _shizukuService.State.ToLabel();

    private async Task EnterServerAddressAsync()
    {
        string? address = await _dialogService.PromptAsync(
            DisplayableText.Settings.ServerAddressTitle,
            DisplayableText.Settings.ServerAddressMessage,
            DisplayableText.Settings.Connect,
            DisplayableText.Common.Cancel,
            _apiDiscoveryService.SavedAddress ?? string.Empty,
            Keyboard.Url);

        if (address is null)
            return;

        if (!await _apiDiscoveryService.UseAddressAsync(address))
            await _dialogService.AlertAsync(DisplayableText.Settings.CouldNotConnectTitle, DisplayableText.Settings.CouldNotConnectMessage(address), DisplayableText.Common.Ok);
    }
}
