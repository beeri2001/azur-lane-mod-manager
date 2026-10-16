using System.Windows.Input;
using AzurLaneModManager.ApiContract.Discovery;
using AzurLaneModManager.DisplayedTexts;
using AzurLaneModManager.Events;
using AzurLaneModManager.MobileApp.ApiIntegration;
using AzurLaneModManager.MobileApp.Services;
using AzurLaneModManager.MobileApp.ShizukuAccess.Connection;
using AzurLaneModManager.MobileApp.Theme;
using AzurLaneModManager.Mvvm;
using AzurLaneModManager.Ui.Services;
using AzurLaneModManager.Ui.Theme;
using AzurLaneModManager.Ui.ViewModels;

namespace AzurLaneModManager.MobileApp.ViewModels;

/// <summary>
/// The settings. Appearance: the theme and the size of the mod cards, each offered as choices with the current one
/// selected. Connections: the mod server's address and Shizuku, each with where it stands now under it.
/// </summary>
public sealed class SettingsViewModel : ViewModelBase
{
    private readonly ThemeService _themeService;
    private readonly ModCardSizeService _modCardSizeService;
    private readonly ApiDiscoveryService _apiDiscoveryService;
    private readonly ShizukuService _shizukuService;
    private readonly IDialogService _dialogService;
    private IReadOnlyList<ModCardPreview> _cardSizePreviewCards = [];
    private double _cardSizePreviewHeightPerWidth = ModCardSizeService.PreviewHeightPerWidth;
    private string _cardSizeDetail = string.Empty;
    private string _serverAddressDetail = string.Empty;
    private string _shizukuDetail = string.Empty;

    /// <summary>
    /// Follow the phone, light and dark, in that order. Tapping one runs its <see cref="FilterChip.SelectCommand"/>.
    /// </summary>
    public IList<FilterChip> ThemeChips { get; }

    /// <summary>
    /// Small, medium and large, in that order. Tapping one runs its <see cref="FilterChip.SelectCommand"/>.
    /// </summary>
    public IList<FilterChip> CardSizeChips { get; }

    /// <summary>
    /// The preview of the chosen card size: one row of made-up cards ("Mod #1", "Mod #2", ...), one for every column
    /// the library shows while the phone is held upright. Never real mods.
    /// </summary>
    public IReadOnlyList<ModCardPreview> CardSizePreviewCards
    {
        get => _cardSizePreviewCards;
        private set => SetProperty(ref _cardSizePreviewCards, value);
    }

    /// <summary>
    /// The shape of the preview's row, as the height its width gives: as tall as one card's preview is at this number
    /// of columns. The page adds the height of a card's text area, so the made-up cards show whole.
    /// </summary>
    public double CardSizePreviewHeightPerWidth
    {
        get => _cardSizePreviewHeightPerWidth;
        private set => SetProperty(ref _cardSizePreviewHeightPerWidth, value);
    }

    /// <summary>
    /// The line under the preview: how many columns the chosen size gives on this phone, upright and sideways.
    /// </summary>
    public string CardSizeDetail
    {
        get => _cardSizeDetail;
        private set => SetProperty(ref _cardSizeDetail, value);
    }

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

    /// <summary>
    /// Show the works of others the app uses, with their licences.
    /// </summary>
    public ICommand OpenCreditsCommand { get; }

    public SettingsViewModel(
        ThemeService themeService,
        ModCardSizeService modCardSizeService,
        ApiDiscoveryService apiDiscoveryService,
        ShizukuService shizukuService,
        IShizukuFormLauncher shizukuFormLauncher,
        IDialogService dialogService,
        INavigationService navigationService,
        IEventBus eventBus,
        IErrorReporter errorReporter,
        ICommandFailureHandler commandFailureHandler) : base(errorReporter, commandFailureHandler)
    {
        _themeService = themeService;
        _modCardSizeService = modCardSizeService;
        _apiDiscoveryService = apiDiscoveryService;
        _shizukuService = shizukuService;
        _dialogService = dialogService;

        EnterServerAddressCommand = CreateAsyncCommand("Entering the server address", EnterServerAddressAsync);
        OpenShizukuFormCommand = CreateAsyncCommand("Opening the Shizuku form", shizukuFormLauncher.ShowAsync);
        OpenCreditsCommand = CreateAsyncCommand("Opening the credits", navigationService.PushAsync<CreditsViewModel>);
        RelayCommand selectThemeCommand = CreateCommand<FilterChip>("Choosing the theme", SelectTheme);
        ThemeChips =
        [
            new FilterChip(DisplayableText.Settings.ThemeFollowPhone, ThemeChoice.System, AppColors.FilterAll, selectThemeCommand),
            new FilterChip(DisplayableText.Settings.ThemeLight, ThemeChoice.Light, AppColors.ThemeLight, selectThemeCommand),
            new FilterChip(DisplayableText.Settings.ThemeDark, ThemeChoice.Dark, AppColors.ThemeDark, selectThemeCommand)
        ];
        RelayCommand selectCardSizeCommand = CreateCommand<FilterChip>("Choosing the mod card size", SelectCardSize);
        CardSizeChips =
        [
            new FilterChip(DisplayableText.Settings.CardSizeSmall, ModCardSize.Small, AppColors.AccentAction, selectCardSizeCommand),
            new FilterChip(DisplayableText.Settings.CardSizeMedium, ModCardSize.Medium, AppColors.AccentAction, selectCardSizeCommand),
            new FilterChip(DisplayableText.Settings.CardSizeLarge, ModCardSize.Large, AppColors.AccentAction, selectCardSizeCommand)
        ];

        ShowChoice(_themeService.Choice);
        ShowCardSize(_modCardSizeService.Choice);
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

    // The user tapped a card size: it is remembered, and the library uses it the next time it appears.
    private void SelectCardSize(FilterChip chip)
    {
        if (chip.Value is not ModCardSize size)
            return;

        _modCardSizeService.Choose(size);
        ShowCardSize(size);
    }

    // The column counts are those of the whole screen, upright and sideways, whichever way the phone is held now.
    private void ShowCardSize(ModCardSize size)
    {
        foreach (FilterChip chip in CardSizeChips)
            chip.IsSelected = chip.Value is ModCardSize chipSize && chipSize == size;

        DisplayInfo display = DeviceDisplay.Current.MainDisplayInfo;
        double shortSide = Math.Min(display.Width, display.Height) / display.Density;
        double longSide = Math.Max(display.Width, display.Height) / display.Density;
        int uprightColumnCount = ModCardSizeService.GetColumnCount(size, shortSide);
        int sidewaysColumnCount = ModCardSizeService.GetColumnCount(size, longSide);

        CardSizePreviewHeightPerWidth = ModCardSizeService.PreviewHeightPerWidth / uprightColumnCount;
        CardSizePreviewCards = Enumerable.Range(0, uprightColumnCount).Select(CreatePreviewCard).ToList();
        CardSizeDetail = DisplayableText.Settings.CardSizeColumns(uprightColumnCount, sidewaysColumnCount);
    }

    private static ModCardPreview CreatePreviewCard(int index) =>
        new ModCardPreview(DisplayableText.Settings.CardSizePreviewName(index + 1), AppColors.PlaceholderAt(index));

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
