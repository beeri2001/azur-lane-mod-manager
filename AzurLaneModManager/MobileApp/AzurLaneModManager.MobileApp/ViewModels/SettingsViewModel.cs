using System.Windows.Input;
using AzurLaneModManager.ApiSearch.Connection;
using AzurLaneModManager.ApiSearch.Discovery;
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
using AzurLaneModManager.Updates;

namespace AzurLaneModManager.MobileApp.ViewModels;

/// <summary>
/// The settings.
/// Appearance: the theme and the size of the mod cards, each offered as choices with the current one selected.
/// Connections: the mod server's address and Shizuku, each with where it stands now under it.
/// About: whether a newer version is available, and the credits.
/// </summary>
public sealed class SettingsViewModel : ViewModelBase
{
    private readonly ModCardSizeService _modCardSizeService;
    private readonly MobileApiDiscovery _apiDiscovery;
    private readonly ShizukuService _shizukuService;
    private readonly VersionRecheckService _versionRecheckService;

    // A check of the found mod server that takes a while (ApiConnectionCheckChanged): shown instead of where it was found until it ends.
    private bool _isCheckingApi;
    private IReadOnlyList<ModCardPreview> _cardSizePreviewCards = [];
    private double _cardSizePreviewHeightPerWidth = ModCard.PreviewHeightPerWidth;
    private string _cardSizeDetail = string.Empty;
    private string _serverAddressDetail = string.Empty;
    private string _shizukuDetail = string.Empty;

    public ThemeChoices ThemeChoices { get; }

    /// <summary>
    /// Small, medium and large, in that order.
    /// Tapping one runs its <see cref="FilterChip.SelectCommand"/>.
    /// </summary>
    public IList<FilterChip> CardSizeChips { get; }

    /// <summary>
    /// The preview of the chosen card size: one row of made-up cards ("Mod #1", "Mod #2", ...), one for every column the library shows while the phone is held upright.
    /// Never real mods.
    /// </summary>
    public IReadOnlyList<ModCardPreview> CardSizePreviewCards
    {
        get => _cardSizePreviewCards;
        private set => SetProperty(ref _cardSizePreviewCards, value);
    }

    /// <summary>
    /// The shape of the preview's row, as the height its width gives: as tall as one card's preview is at this number of columns.
    /// The page adds the height of a card's text area, so the made-up cards show whole.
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
    /// The address of the computer that runs the Api, typed in the row, for networks where the automatic search cannot work.
    /// </summary>
    public InlineValueEntry ServerAddressEntry { get; }

    public ICommand OpenShizukuFormCommand { get; }

    /// <summary>
    /// Whether a newer version is available; a tap opens the release's page.
    /// </summary>
    public StatusCard UpdatesCard { get; }

    /// <summary>
    /// The update check's card, which also skips a newer version.
    /// </summary>
    public UpdateCardViewModel Updates { get; }

    /// <summary>
    /// The update row's button, download progress and messages.
    /// </summary>
    public MobileUpdateViewModel MobileUpdate { get; }

    /// <summary>
    /// The game files row: "Scan game files for unknown mods", what the last scan found, and the offer to send it to the mod server for import.
    /// </summary>
    public GameFileImportViewModel GameFileImport { get; }

    /// <summary>
    /// Show the works of others the app uses, with their licences.
    /// </summary>
    public ICommand OpenCreditsCommand { get; }

    /// <summary>
    /// The page is shown: the connection to the mod server is checked, so one that went away (or moved to another port) is searched for again; one that answers is asked
    ///  again for its version and the latest release.
    /// </summary>
    public ICommand AppearingCommand { get; }

    public SettingsViewModel(
        ThemeService themeService,
        ModCardSizeService modCardSizeService,
        MobileApiDiscovery apiDiscovery,
        ShizukuService shizukuService,
        ShizukuFormLauncher shizukuFormLauncher,
        UpdateCardViewModel updateCard,
        VersionRecheckService versionRecheckService,
        MobileUpdateViewModel mobileUpdate,
        GameFileImportViewModel gameFileImport,
        INavigationService navigationService,
        IEventBus eventBus,
        IErrorReporter errorReporter,
        ICommandFailureHandler commandFailureHandler) : base(errorReporter, commandFailureHandler)
    {
        _modCardSizeService = modCardSizeService;
        _apiDiscovery = apiDiscovery;
        _shizukuService = shizukuService;
        _versionRecheckService = versionRecheckService;
        MobileUpdate = mobileUpdate;
        GameFileImport = gameFileImport;

        ServerAddressEntry = new InlineValueEntry(
            DisplayableText.Actions.Settings.EnterServerAddress,
            ReadServerAddress,
            UseServerAddressAsync,
            errorReporter,
            commandFailureHandler);
        OpenShizukuFormCommand = CreateAsyncCommand(DisplayableText.Actions.Navigation.OpenShizukuForm, shizukuFormLauncher.ShowAsync);
        OpenCreditsCommand = CreateAsyncCommand(DisplayableText.Actions.Navigation.OpenCredits, navigationService.PushAsync<CreditsViewModel>);
        AppearingCommand = CreateAsyncCommand(DisplayableText.Actions.Settings.Appear, AppearAsync);
        UpdatesCard = updateCard.Card;
        Updates = updateCard;
        ThemeChoices = new ThemeChoices(themeService, DisplayableText.Settings.ThemeFollowPhone, errorReporter);
        RelayCommand selectCardSizeCommand = CreateCommand<FilterChip>(DisplayableText.Actions.Settings.ChooseModCardSize, SelectCardSize);
        CardSizeChips =
        [
            new FilterChip(DisplayableText.Settings.CardSizeSmall, ModCardSize.Small, AppColors.AccentAction, selectCardSizeCommand),
            new FilterChip(DisplayableText.Settings.CardSizeMedium, ModCardSize.Medium, AppColors.AccentAction, selectCardSizeCommand),
            new FilterChip(DisplayableText.Settings.CardSizeLarge, ModCardSize.Large, AppColors.AccentAction, selectCardSizeCommand)
        ];

        ShowCardSize(_modCardSizeService.Choice);
        ShowApiState(_apiDiscovery.State, _apiDiscovery.Api);
        ShowShizukuState();

        _shizukuService.StateChanged += OnShizukuStateChanged;
        eventBus.Subscribe<ApiDiscoveryStateChanged>(OnApiDiscoveryStateChanged, EventDelivery.OnMainThread);
        eventBus.Subscribe<ApiConnectionCheckChanged>(OnApiConnectionCheckChanged, EventDelivery.OnMainThread);
    }

    // The connection is checked on its own first: the recheck does nothing while an earlier one still waits for the latest release.
    private async Task AppearAsync()
    {
        await _apiDiscovery.CheckConnectionAsync();
        _versionRecheckService.Start();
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

        CardSizePreviewHeightPerWidth = ModCard.PreviewHeightPerWidth / uprightColumnCount;
        IEnumerable<ModCardPreview> query =
            from index in Enumerable.Range(0, uprightColumnCount)
            select CreatePreviewCard(index);

        CardSizePreviewCards = query.ToList();
        CardSizeDetail = DisplayableText.Settings.CardSizeColumns(uprightColumnCount, sidewaysColumnCount);
    }

    private static ModCardPreview CreatePreviewCard(int index) =>
        new ModCardPreview(DisplayableText.Settings.CardSizePreviewName(index + 1), AppColors.PlaceholderAt(index));

    private void OnApiDiscoveryStateChanged(ApiDiscoveryStateChanged discoveryChange) =>
        ShowApiState(discoveryChange.State, discoveryChange.Api);

    private void OnApiConnectionCheckChanged(ApiConnectionCheckChanged checkChange)
    {
        _isCheckingApi = checkChange.IsChecking;
        ShowApiState(_apiDiscovery.State, _apiDiscovery.Api);
    }

    private void OnShizukuStateChanged(object? sender, EventArgs eventArgs) =>
        ShowShizukuState();

    private void ShowApiState(ApiDiscoveryState state, DiscoveredApi? api)
    {
        if (state == ApiDiscoveryState.Found && api is not null && _isCheckingApi)
            ServerAddressDetail = DisplayableText.Settings.ServerChecking;
        else if (state == ApiDiscoveryState.Found && api is not null)
            ServerAddressDetail = DescribeFoundServer(api.BaseUri);
        else if (state == ApiDiscoveryState.NotFound)
            ServerAddressDetail = DisplayableText.Settings.ServerNotFound;
        else if (state == ApiDiscoveryState.OtherVersion)
            ServerAddressDetail = DisplayableText.Settings.ServerVersionMismatch;
        else if (state == ApiDiscoveryState.PermissionRequired)
            ServerAddressDetail = DisplayableText.Settings.ServerPermissionRequired;
        else
            ServerAddressDetail = DisplayableText.Settings.ServerSearching;
    }

    // The server counts as entered by hand when it is at the address the user typed in, however this search reached it.
    private string DescribeFoundServer(Uri baseUri) =>
        _apiDiscovery.IsSavedAddress(baseUri)
            ? DisplayableText.Settings.ServerAtEnteredAddress(baseUri.Authority)
            : DisplayableText.Settings.ServerFoundAutomatically(baseUri.Authority);

    private void ShowShizukuState() =>
        ShizukuDetail = _shizukuService.State.ToLabel();

    private string ReadServerAddress() =>
        _apiDiscovery.SavedAddress ?? string.Empty;

    // An empty address goes back to searching automatically; the search's state shows on the row.
    private async Task<string?> UseServerAddressAsync(string entered)
    {
        string address = entered.Trim();
        if (address.Length == 0)
        {
            _apiDiscovery.ForgetAddress();
            return null;
        }

        ServerAddressDetail = DisplayableText.Settings.Connecting(address);
        bool isUsed = await _apiDiscovery.UseAddressAsync(address);
        ShowApiState(_apiDiscovery.State, _apiDiscovery.Api);

        return isUsed ? null : DisplayableText.Settings.CouldNotConnect(address);
    }
}
