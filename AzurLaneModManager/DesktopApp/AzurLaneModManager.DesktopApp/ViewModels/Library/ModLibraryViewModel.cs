using System.Collections.ObjectModel;
using System.Net;
using System.Text.Json;
using System.Windows.Input;
using AzurLaneModManager.ApiSearch.Discovery;
using AzurLaneModManager.DesktopApp.ApiIntegration.Clients;
using AzurLaneModManager.DesktopApp.ApiIntegration.Discovery;
using AzurLaneModManager.DesktopApp.ApiIntegration.Images;
using AzurLaneModManager.DesktopApp.ModEditing;
using AzurLaneModManager.DesktopApp.ModEditing.Events;
using AzurLaneModManager.DesktopApp.ModEditing.Results;
using AzurLaneModManager.DesktopApp.ModUpload;
using AzurLaneModManager.DesktopApp.Navigation;
using AzurLaneModManager.DisplayedTexts;
using AzurLaneModManager.Events;
using AzurLaneModManager.ModGroups;
using AzurLaneModManager.Mods;
using AzurLaneModManager.Mvvm;
using AzurLaneModManager.ShipsAndCharacters;
using AzurLaneModManager.Ui;
using AzurLaneModManager.Ui.Services;
using AzurLaneModManager.Ui.ViewModels;

namespace AzurLaneModManager.DesktopApp.ViewModels.Library;

/// <summary>
/// The mod library: every mod on the mod server as a card, narrowed down by the search, the favourites and the type and subtype filters.
/// A click on a card opens the mod's details.
/// Several mods can be selected (<see cref="ToggleCardCommand"/>, <see cref="SelectRangeCommand"/>, <see cref="SelectCardCommand"/>); while some are, a click adds
///  or removes a card (<see cref="ClickCardCommand"/>), and a bar makes them favourites, exports them (<see cref="ExportDialog"/>) or deletes them.
/// Only cards the search and the filters show stay selected.
/// The library reads the mod server again each time it shows, and when the search for the mod server ends.
/// </summary>
public sealed class ModLibraryViewModel : ViewModelBase
{
    private readonly ModCatalogClient _modCatalogClient;
    private readonly DesktopApiDiscovery _discovery;
    private readonly ModSearch _modSearch;
    private readonly ShipOrCharacterNameFormatter _shipOrCharacterNameFormatter;
    private readonly ModCategoryNamer _categoryNamer;
    private readonly INavigationService _navigationService;
    private readonly ModDetailsViewModel _modDetailsViewModel;
    private readonly ModEditService _modEditService;
    private readonly ModGroupService _modGroupService;
    private readonly IDialogService _dialogService;
    private readonly SemaphoreSlim _loadLock = new SemaphoreSlim(1, 1);
    private readonly FilteredItems<ModCard> _filteredCards = new FilteredItems<ModCard>();
    // The picture each card shows or is getting, so a reload gives a card a new image only when its picture changed.
    private readonly Dictionary<Guid, Uri> _previewUrisById = [];
    private readonly CardImageCache _cardImageCache;
    private List<ModCard> _allCards = [];
    private static readonly IReadOnlyDictionary<UnavailableReason, string> UnavailableTexts = new Dictionary<UnavailableReason, string>
    {
        [UnavailableReason.Searching] = DisplayableText.ModList.Loading,
        [UnavailableReason.NotConnected] = DisplayableText.DesktopLibrary.NotConnected,
        [UnavailableReason.OtherVersion] = DisplayableText.DesktopLibrary.VersionMismatch,
        [UnavailableReason.LoadFailed] = DisplayableText.DesktopLibrary.LoadFailed,
        [UnavailableReason.CatalogUnavailable] = DisplayableText.DesktopLibrary.CatalogUnavailable,
    };
    // The heading and the line of the panel that says the library cannot be read from the mod server.
    private static readonly IReadOnlyDictionary<UnavailableReason, (string Title, string Hint)> NotConnectedTexts = new Dictionary<UnavailableReason, (string Title, string Hint)>
    {
        [UnavailableReason.NotConnected] = (DisplayableText.DesktopLibrary.NotConnectedTitle, DisplayableText.DesktopLibrary.NotConnectedHint),
        [UnavailableReason.OtherVersion] = (DisplayableText.DesktopLibrary.VersionMismatchTitle, DisplayableText.DesktopLibrary.VersionMismatchHint),
        [UnavailableReason.CatalogUnavailable] = (DisplayableText.DesktopLibrary.CatalogUnavailableTitle, DisplayableText.DesktopLibrary.CatalogUnavailableHint)
    };
    // Why the last load shows no mods although there may be some, or null when it read the catalog.
    private UnavailableReason? _unavailableReason;
    private string _emptyText = DisplayableText.ModList.Loading;
    private bool _isNotConnected;
    private string _notConnectedTitle = DisplayableText.DesktopLibrary.NotConnectedTitle;
    private string _notConnectedHint = DisplayableText.DesktopLibrary.NotConnectedHint;
    // The card a Shift+click selects from: the last one clicked to select or deselect.
    private ModCard? _selectionAnchor;
    private int _selectedCount;
    private bool _isBusy;

    /// <summary>
    /// The cards that pass the search and the filters.
    /// </summary>
    public ObservableCollection<ModCard> Cards => _filteredCards.Items;

    public ModFilters Filters { get; }

    /// <summary>
    /// The cards' hearts, and what a change of the favourites has to say.
    /// </summary>
    public FavouritesViewModel Favourites { get; }

    /// <summary>
    /// What to show instead of the cards when there are none: still loading, not connected, reading failed, no mods at all, or no mods matching the filters.
    /// </summary>
    public string EmptyText
    {
        get => _emptyText;
        private set => SetProperty(ref _emptyText, value);
    }

    /// <summary>
    /// Whether the search for the mod server ended without finding it, or found one of another version, so the library cannot be read: the page says so
    ///  (<see cref="NotConnectedTitle"/>, <see cref="NotConnectedHint"/>) with a way to search again (<see cref="SearchAgainCommand"/>), instead of <see cref="EmptyText"/>.
    /// </summary>
    public bool IsNotConnected
    {
        get => _isNotConnected;
        private set => SetProperty(ref _isNotConnected, value);
    }

    /// <summary>
    /// The heading of the panel <see cref="IsNotConnected"/> shows: not connected, the mod server is another version, or it cannot open its catalog.
    /// </summary>
    public string NotConnectedTitle
    {
        get => _notConnectedTitle;
        private set => SetProperty(ref _notConnectedTitle, value);
    }

    /// <summary>
    /// The line under <see cref="NotConnectedTitle"/>, saying what to do.
    /// </summary>
    public string NotConnectedHint
    {
        get => _notConnectedHint;
        private set => SetProperty(ref _notConnectedHint, value);
    }

    public ICommand SearchAgainCommand { get; }

    /// <summary>
    /// Read the mod server's catalog and show it, for when the page appears.
    /// </summary>
    public ICommand LoadCommand { get; }

    /// <summary>
    /// A plain click on the card it is given: it opens the mod's details, or, while cards are selected, selects or deselects the card.
    /// </summary>
    public ICommand ClickCardCommand { get; }

    /// <summary>
    /// Select the card it is given, or deselect it when it is selected (Ctrl+click).
    /// </summary>
    public ICommand ToggleCardCommand { get; }

    /// <summary>
    /// Select the cards from the last one selected or deselected by a click up to the one it is given, and deselect the others (Shift+click, as in Windows' Explorer).
    /// </summary>
    public ICommand SelectRangeCommand { get; }

    /// <summary>
    /// Select the card it is given (holding it down), which starts selecting.
    /// </summary>
    public ICommand SelectCardCommand { get; }

    public ICommand OpenImportCommand { get; }

    /// <summary>
    /// Whether any card is selected: the selection bar shows instead of the title, and a click on a card selects or deselects it.
    /// </summary>
    public bool IsSelecting => _selectedCount > 0;

    /// <summary>
    /// "3 mods selected".
    /// </summary>
    public string SelectedText => DisplayableText.DesktopLibrary.SelectedCount(_selectedCount);

    /// <summary>
    /// "Select all 218", the number of cards shown.
    /// </summary>
    public string SelectAllText => DisplayableText.DesktopLibrary.SelectAll(Cards.Count);

    /// <summary>
    /// Whether the bar can be used: not while mods are deleted.
    /// </summary>
    public bool IsBarEnabled => !_isBusy;

    /// <summary>
    /// Whether every selected mod is a favourite, so <see cref="ChangeSelectedFavouritesCommand"/> takes them out instead of adding them.
    /// </summary>
    public bool AreSelectedFavourites => IsSelecting && Cards.All(card => card.IsFavourite || !card.IsSelected);

    /// <summary>
    /// "Add to Favourites", or "Remove from Favourites" when every selected mod is one.
    /// </summary>
    public string ChangeSelectedFavouritesText => AreSelectedFavourites ? Favourites.RemoveText : Favourites.AddText;

    /// <summary>
    /// Make the selected mods favourites, or take them all out when every one is a favourite already.
    /// </summary>
    public ICommand ChangeSelectedFavouritesCommand { get; }

    public ICommand SelectAllCommand { get; }

    public ICommand ClearSelectionCommand { get; }

    /// <summary>
    /// Delete the selected mods, after asking.
    /// </summary>
    public ICommand DeleteSelectedCommand { get; }

    /// <summary>
    /// Open the export's dialog for the selected mods.
    /// </summary>
    public ICommand ExportSelectedCommand { get; }

    /// <summary>
    /// The export's dialog, over the library while it is open.
    /// </summary>
    public ModExportDialogViewModel ExportDialog { get; }

    public ModLibraryViewModel(
        ModCatalogClient modCatalogClient,
        CardImageCache cardImageCache,
        DesktopApiDiscovery discovery,
        ModSearch modSearch,
        ShipOrCharacterNameFormatter shipOrCharacterNameFormatter,
        ModCategoryNamer categoryNamer,
        INavigationService navigationService,
        ModDetailsViewModel modDetailsViewModel,
        ModEditService modEditService,
        ModGroupService modGroupService,
        FavouritesViewModel favourites,
        ModExportDialogViewModel exportDialog,
        IDialogService dialogService,
        SectionNavigator sectionNavigator,
        IEventBus eventBus,
        IErrorReporter errorReporter,
        ICommandFailureHandler commandFailureHandler)
        : base(errorReporter, commandFailureHandler)
    {
        _modCatalogClient = modCatalogClient;
        _cardImageCache = cardImageCache;
        _discovery = discovery;
        _modSearch = modSearch;
        _shipOrCharacterNameFormatter = shipOrCharacterNameFormatter;
        _categoryNamer = categoryNamer;
        _navigationService = navigationService;
        _modDetailsViewModel = modDetailsViewModel;
        _modEditService = modEditService;
        _modGroupService = modGroupService;
        Favourites = favourites;
        ExportDialog = exportDialog;
        _dialogService = dialogService;

        Filters = new ModFilters(modSearch, categoryNamer, errorReporter);
        Filters.Changed += OnFiltersChanged;
        LoadCommand = CreateAsyncCommand(DisplayableText.Actions.ModLibrary.Load, LoadAsync);
        ClickCardCommand = CreateAsyncCommand<ModCard>(DisplayableText.Actions.ModLibrary.ClickMod, ClickCardAsync);
        ToggleCardCommand = CreateCommand<ModCard>(DisplayableText.Actions.ModLibrary.ToggleModSelection, ToggleSelection);
        SelectRangeCommand = CreateCommand<ModCard>(DisplayableText.Actions.ModLibrary.SelectModRange, SelectRange);
        SelectCardCommand = CreateCommand<ModCard>(DisplayableText.Actions.ModLibrary.SelectMod, Select);
        OpenImportCommand = CreateAsyncCommand(DisplayableText.Actions.Navigation.OpenImport, () => sectionNavigator.ShowAsync(DesktopSection.Import));
        SelectAllCommand = CreateCommand(DisplayableText.Actions.ModLibrary.SelectAllShown, SelectAll);
        ClearSelectionCommand = CreateCommand(DisplayableText.Actions.ModLibrary.ClearSelection, ClearSelection);
        ChangeSelectedFavouritesCommand = CreateAsyncCommand(DisplayableText.Actions.ModGroups.ChangeSelected, ChangeSelectedFavouritesAsync);
        DeleteSelectedCommand = CreateAsyncCommand(DisplayableText.Actions.ModLibrary.DeleteSelected, DeleteSelectedAsync);
        ExportSelectedCommand = CreateCommand(DisplayableText.Actions.ModLibrary.OpenExportOfSelected, ExportSelected);
        SearchAgainCommand = CreateAsyncCommand(DisplayableText.Actions.ModLibrary.SearchModServerAgain, _discovery.SearchAsync);

        // The view model lives as long as the app, so the subscriptions are never removed.
        eventBus.Subscribe<ApiDiscoveryStateChanged>(OnApiDiscoveryStateChanged, EventDelivery.OnMainThread);
        eventBus.Subscribe<ModsUploaded>(OnModsUploaded, EventDelivery.OnMainThread);
        eventBus.Subscribe<ModEdited>(OnModEdited, EventDelivery.OnMainThread);
        eventBus.Subscribe<ModCopied>(OnModCopied, EventDelivery.OnMainThread);
        eventBus.Subscribe<ModsDeleted>(OnModsDeleted, EventDelivery.OnMainThread);
        eventBus.Subscribe<ModGroupsChanged>(OnModGroupsChanged, EventDelivery.OnMainThread);
        eventBus.Subscribe<ShipsAndCharactersChanged>(OnShipsAndCharactersChanged, EventDelivery.OnMainThread);
    }

    /// <summary>
    /// Read the mod server's catalog and show it, keeping the search and the filters.
    /// </summary>
    public async Task LoadAsync()
    {
        MainThreadGuard.ThrowIfNotOnMainThread();

        // Loads can follow each other closely (the page shows as the mod server is found); one after the other, the last read wins.
        await _loadLock.WaitAsync();
        try
        {
            await ReadAndShowModsAsync();
        }
        finally
        {
            _loadLock.Release();
        }
    }

    // A plain click: while cards are selected it selects or deselects the card, otherwise it opens the mod.
    private async Task ClickCardAsync(ModCard card)
    {
        if (IsSelecting)
            ToggleSelection(card);
        else
            await OpenModAsync(card);
    }

    // Selects the card, or deselects it when it is selected.
    // A Shift+click selects from it.
    private void ToggleSelection(ModCard card)
    {
        if (_isBusy)
            return;

        card.IsSelected = !card.IsSelected;
        _selectionAnchor = card;
        OnSelectionChanged();
    }

    // A long press: selects the card, which starts selecting; a selected card stays selected.
    // A Shift+click selects from it.
    private void Select(ModCard card)
    {
        if (_isBusy)
            return;

        card.IsSelected = true;
        _selectionAnchor = card;
        OnSelectionChanged();
    }

    // Selects the cards from the last one clicked to select or deselect up to this one, in the order they are shown, and deselects the others, as in Windows' Explorer.
    // Without such a card, only this one is selected.
    private void SelectRange(ModCard card)
    {
        if (_isBusy)
            return;

        int anchorIndex = _selectionAnchor is null ? -1 : Cards.IndexOf(_selectionAnchor);
        int cardIndex = Cards.IndexOf(card);
        if (cardIndex < 0)
            return;

        if (anchorIndex < 0)
        {
            anchorIndex = cardIndex;
            _selectionAnchor = card;
        }

        int firstIndex = Math.Min(anchorIndex, cardIndex);
        int lastIndex = Math.Max(anchorIndex, cardIndex);
        for (int index = 0; index < Cards.Count; index++)
            Cards[index].IsSelected = index >= firstIndex && index <= lastIndex;

        OnSelectionChanged();
    }

    private async Task ReadAndShowModsAsync()
    {
        DiscoveredApi? api = _discovery.Api;
        if (api is null)
        {
            // While the mod server is looked for, the search's end loads the library again: until then the cards that show stay, or the library says it is still loading.
            ApiDiscoveryState state = _discovery.State;
            bool isSearching = state is not (ApiDiscoveryState.NotFound or ApiDiscoveryState.OtherVersion);
            if (isSearching && _allCards.Count > 0)
                return;

            if (isSearching)
                ShowUnavailable(UnavailableReason.Searching);
            else
                ShowUnavailable(state == ApiDiscoveryState.OtherVersion ? UnavailableReason.OtherVersion : UnavailableReason.NotConnected);
            return;
        }

        IReadOnlyList<Mod> mods;
        try
        {
            mods = await _modCatalogClient.GetModsAsync(api, CancellationToken.None);
        }
        // The mod server answers so when it refuses its catalog; it is checked first, as it is an HttpRequestException too.
        catch (HttpRequestException exception) when (exception.StatusCode == HttpStatusCode.ServiceUnavailable)
        {
            ShowUnavailable(UnavailableReason.CatalogUnavailable);
            return;
        }
        catch (Exception exception) when (exception is HttpRequestException or TaskCanceledException or JsonException)
        {
            // Not "no mods": the library is empty because reading failed, and the page must not claim otherwise.
            ShowUnavailable(UnavailableReason.LoadFailed);
            return;
        }

        try
        {
            await _modGroupService.RefreshAsync(api);
        }
        catch (Exception exception) when (exception is HttpRequestException or TaskCanceledException or JsonException)
        {
            // The mods were read, so they show, with the favourites as they were known before; the next load reads them again.
        }

        ShowMods(mods, api);
    }

    // A mod the library already has keeps its card, which updates itself; only a new mod gets a new card.
    private void ShowMods(IReadOnlyList<Mod> mods, DiscoveredApi api)
    {
        Dictionary<Guid, ModCard> cardsById = _allCards.ToDictionary(card => card.Id);
        IEnumerable<ModCard> cardQuery =
            from mod in mods
            select ShowMod(mod, cardsById, api);

        _allCards = cardQuery.ToList();
        _unavailableReason = null;

        IEnumerable<Guid> shownIdQuery =
            from card in _allCards
            select card.Id;

        HashSet<Guid> shownIds = shownIdQuery.ToHashSet();
        IEnumerable<Guid> query =
            from id in _previewUrisById.Keys
            where !shownIds.Contains(id)
            select id;

        List<Guid> removedIds = query.ToList();

        foreach (Guid removedId in removedIds)
            _previewUrisById.Remove(removedId);

        _cardImageCache.DeleteAllBut(mods);

        Filters.ShowOptionsOf(_allCards);
        ShowFavourites();
        ApplyFilters();
    }

    // The filters keep their options and what was chosen, for when the mod server can be read again.
    private void ShowUnavailable(UnavailableReason reason)
    {
        _allCards = [];
        _previewUrisById.Clear();
        _unavailableReason = reason;

        ApplyFilters();
    }

    private ModCard ShowMod(Mod mod, Dictionary<Guid, ModCard> cardsById, DiscoveredApi api)
    {
        if (cardsById.TryGetValue(mod.Id, out ModCard? card))
            card.Update(mod);
        else
            card = new ModCard(mod, _modSearch, _shipOrCharacterNameFormatter, _categoryNamer);

        ShowPreview(card, api);
        return card;
    }

    private void ShowPreview(ModCard card, DiscoveredApi api)
    {
        if (!card.Mod.HasPreviewImage)
        {
            _previewUrisById.Remove(card.Id);
            card.ShowPreview(null);
            return;
        }

        // The card image is the card's part of the preview, made small; a mod without one yet shows its whole preview, which the card crops the same way.
        Uri previewUri = card.Mod.HasCardImage ? _modCatalogClient.GetCardImageUri(api, card.Mod) : _modCatalogClient.GetPreviewUri(api, card.Mod);
        if (IsShownPreview(card, previewUri))
            return;

        // A card shows a local file, which a view built again reads at once; downloading the image for every view built left some cards empty.
        // A new card shows its letter until the file is there, a changed one its earlier picture.
        _previewUrisById[card.Id] = previewUri;
        Mod mod = card.Mod;
        Task.Run(() => ShowCachedPreviewAsync(card, mod, api, previewUri));
    }

    private async Task ShowCachedPreviewAsync(ModCard card, Mod mod, DiscoveredApi api, Uri previewUri)
    {
        try
        {
            string path = await _cardImageCache.GetAsync(api, mod, CancellationToken.None);
            MainThread.BeginInvokeOnMainThread(() => ShowPreviewFile(card, previewUri, path));
        }
        catch (Exception exception) when (exception is HttpRequestException or OperationCanceledException or IOException or UnauthorizedAccessException)
        {
            // The card shows its letter, and the next load tries again.
            MainThread.BeginInvokeOnMainThread(() => ForgetPreview(card, previewUri));
        }
    }

    // A later load may have given the card another picture meanwhile; that one stays.
    private void ShowPreviewFile(ModCard card, Uri previewUri, string path)
    {
        if (IsShownPreview(card, previewUri))
            card.ShowPreview(ImageSource.FromFile(path));
    }

    private void ForgetPreview(ModCard card, Uri previewUri)
    {
        if (!IsShownPreview(card, previewUri))
            return;

        _previewUrisById.Remove(card.Id);
        card.ShowPreview(null);
    }

    private bool IsShownPreview(ModCard card, Uri previewUri) =>
        _previewUrisById.TryGetValue(card.Id, out Uri? shownUri) && shownUri == previewUri;

    // The cards' hearts and the filter's number, from the groups as the app read them last.
    private void ShowFavourites()
    {
        foreach (ModCard card in _allCards)
            card.IsFavourite = _modGroupService.IsFavourite(card.Id);

        Filters.ShowFavourites(_modGroupService.Favourites);
    }

    private void OnModGroupsChanged(ModGroupsChanged change)
    {
        ShowFavourites();
        ApplyFilters();
    }

    private void OnFiltersChanged(object? sender, EventArgs eventArgs) =>
        ApplyFilters();

    // The ships' names are on the cards and in what the search looks in.
    private void OnShipsAndCharactersChanged(ShipsAndCharactersChanged change)
    {
        foreach (ModCard card in _allCards)
            card.Update(card.Mod);

        ApplyFilters();
    }

    private void ApplyFilters()
    {
        IEnumerable<ModCard> query =
            from card in _allCards
            where Filters.Matches(card)
            select card;

        List<ModCard> matches = query.ToList();

        // In place, so the page keeps its scroll position; a card whose mod changed updates itself (ModCard.Update).
        _filteredCards.Show(matches);

        Filters.ShowResult(matches.Count, _allCards.Count);
        EmptyText = _unavailableReason is UnavailableReason reason
            ? UnavailableTexts[reason]
            : _allCards.Count == 0 ? DisplayableText.ModList.NoMods : DisplayableText.ModList.NoMatches;
        if (_unavailableReason is UnavailableReason notConnectedReason && NotConnectedTexts.TryGetValue(notConnectedReason, out (string Title, string Hint) notConnectedTexts))
        {
            NotConnectedTitle = notConnectedTexts.Title;
            NotConnectedHint = notConnectedTexts.Hint;
            IsNotConnected = true;
        }
        else
        {
            IsNotConnected = false;
        }
        KeepSelectionToShownCards();
    }

    // A card the search or the filters hide, or whose mod is gone, is no longer selected: the bar acts only on what is shown.
    private void KeepSelectionToShownCards()
    {
        HashSet<ModCard> shownCards = Cards.ToHashSet();
        IEnumerable<ModCard> hiddenQuery =
            from card in _allCards
            where card.IsSelected
            where !shownCards.Contains(card)
            select card;

        foreach (ModCard card in hiddenQuery)
            card.IsSelected = false;

        if (_selectionAnchor is not null && !shownCards.Contains(_selectionAnchor))
            _selectionAnchor = null;

        OnSelectionChanged();
    }

    private void OnSelectionChanged()
    {
        _selectedCount = Cards.Count(card => card.IsSelected);
        OnPropertyChanged(nameof(IsSelecting));
        OnPropertyChanged(nameof(SelectedText));
        OnPropertyChanged(nameof(SelectAllText));
        OnPropertyChanged(nameof(AreSelectedFavourites));
        OnPropertyChanged(nameof(ChangeSelectedFavouritesText));
    }

    private void SelectAll()
    {
        if (_isBusy)
            return;

        foreach (ModCard card in Cards)
            card.IsSelected = true;

        OnSelectionChanged();
    }

    private void ClearSelection()
    {
        if (_isBusy)
            return;

        foreach (ModCard card in _allCards)
            card.IsSelected = false;

        _selectionAnchor = null;
        OnSelectionChanged();
    }

    private List<ModCard> FindSelectedCards()
    {
        IEnumerable<ModCard> query =
            from card in Cards
            where card.IsSelected
            select card;

        return query.ToList();
    }

    // The selection stays, for what comes next.
    private async Task ChangeSelectedFavouritesAsync()
    {
        List<ModCard> selectedCards = FindSelectedCards();
        if (_isBusy || selectedCards.Count == 0)
            return;

        // Adding one that is a favourite already changes nothing, so it is left out of what the notice names.
        bool removes = AreSelectedFavourites;
        IEnumerable<Mod> modQuery =
            from card in selectedCards
            where card.IsFavourite == removes
            select card.Mod;

        List<Mod> mods = modQuery.ToList();
        if (removes)
            await Favourites.RemoveAsync(mods);
        else
            await Favourites.AddAsync(mods);
    }

    // After asking; the deleted mods' cards go with the reload that follows.
    private async Task DeleteSelectedAsync()
    {
        List<ModCard> selectedCards = FindSelectedCards();
        if (_isBusy || selectedCards.Count == 0)
            return;

        bool deletes = await _dialogService.ConfirmAsync(
            DisplayableText.DesktopLibrary.DeleteTitle(selectedCards.Count),
            DisplayableText.DesktopLibrary.DeleteMessage(selectedCards.Count),
            DisplayableText.DesktopLibrary.Delete,
            DisplayableText.DesktopLibrary.DeleteKeep);
        if (!deletes)
            return;

        DiscoveredApi? api = _discovery.Api;
        if (api is null)
        {
            await _dialogService.AlertAsync(DisplayableText.DesktopLibrary.SelectionNotConnectedTitle, DisplayableText.DesktopLibrary.NotConnected, DisplayableText.Common.Ok);
            return;
        }

        IEnumerable<Guid> idQuery =
            from card in selectedCards
            select card.Id;

        List<Guid> modIds = idQuery.ToList();
        ModBatchResult result = await RunBusyAsync(() => _modEditService.DeleteAsync(api, modIds));
        if (result.FailedCount > 0)
            await _dialogService.AlertAsync(DisplayableText.DesktopLibrary.NotDeletedTitle, DisplayableText.DesktopLibrary.NotDeleted(result.FailedCount), DisplayableText.Common.Ok);
    }

    // The selection stays, for what comes next.
    private void ExportSelected()
    {
        List<ModCard> selectedCards = FindSelectedCards();
        if (_isBusy || selectedCards.Count == 0)
            return;

        IEnumerable<Mod> modQuery =
            from card in selectedCards
            select card.Mod;

        List<Mod> mods = modQuery.ToList();
        ExportDialog.Open(mods);
    }

    private async Task<ModBatchResult> RunBusyAsync(Func<Task<ModBatchResult>> changeAsync)
    {
        _isBusy = true;
        OnPropertyChanged(nameof(IsBarEnabled));
        try
        {
            return await changeAsync();
        }
        finally
        {
            _isBusy = false;
            OnPropertyChanged(nameof(IsBarEnabled));
        }
    }

    private async Task OpenModAsync(ModCard card)
    {
        // The whole preview, not the card's picture, which may be the small card image.
        DiscoveredApi? api = _discovery.Api;
        Uri? previewUri = api is not null && card.Mod.HasPreviewImage ? _modCatalogClient.GetPreviewUri(api, card.Mod) : null;

        _modDetailsViewModel.Show(card, previewUri);
        await _navigationService.PushAsync<ModDetailsViewModel>();
    }

    // The uploaded mods are in the mod server's library now.
    private Task OnModsUploaded(ModsUploaded upload) =>
        LoadAsync();

    // The edited mod's card shows its new details; the cards are the same, so the details page's card follows too.
    private Task OnModEdited(ModEdited edit) =>
        LoadAsync();

    // The copy gets a card of its own.
    private Task OnModCopied(ModCopied copy) =>
        LoadAsync();

    // The deleted mods' cards go.
    private Task OnModsDeleted(ModsDeleted deletion) =>
        LoadAsync();

    // Every change: a search that starts again turns "not connected" into "loading", while cards that show stay until the mod server is found or not.
    private Task OnApiDiscoveryStateChanged(ApiDiscoveryStateChanged discoveryChange) =>
        LoadAsync();

    // Why the library shows no mods although there may be some.
    private enum UnavailableReason
    {
        #region The mod server

        Searching = 10,
        NotConnected = 11,
        OtherVersion = 12,

        #endregion

        #region Reading the catalog

        LoadFailed = 20,
        CatalogUnavailable = 21,

        #endregion
    }
}
