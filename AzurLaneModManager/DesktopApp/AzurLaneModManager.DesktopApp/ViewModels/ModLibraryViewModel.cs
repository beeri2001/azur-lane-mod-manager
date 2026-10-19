using System.Collections.ObjectModel;
using System.Text.Json;
using System.Windows.Input;
using AzurLaneModManager.ApiContract.Discovery;
using AzurLaneModManager.DesktopApp.ApiIntegration;
using AzurLaneModManager.DesktopApp.ModEditing;
using AzurLaneModManager.DesktopApp.ModUpload;
using AzurLaneModManager.DesktopApp.Navigation;
using AzurLaneModManager.DisplayedTexts;
using AzurLaneModManager.Events;
using AzurLaneModManager.Mods;
using AzurLaneModManager.Mvvm;
using AzurLaneModManager.Ui;
using AzurLaneModManager.Ui.Services;
using AzurLaneModManager.Ui.ViewModels;

namespace AzurLaneModManager.DesktopApp.ViewModels;

/// <summary>
/// The mod library: every mod on the mod server as a card, narrowed down by the search and the type and subtype filters.
/// A click on a card opens the mod's details. The library reads the mod server again each time it shows, and when the
/// search for the mod server ends.
/// </summary>
public sealed class ModLibraryViewModel : ViewModelBase
{
    private readonly ModCatalogClient _modCatalogClient;
    private readonly DesktopApiDiscovery _discovery;
    private readonly ModSearch _modSearch;
    private readonly INavigationService _navigationService;
    private readonly ModDetailsViewModel _modDetailsViewModel;
    private readonly SemaphoreSlim _loadLock = new SemaphoreSlim(1, 1);
    private readonly FilteredItems<ModCard> _filteredCards = new FilteredItems<ModCard>();
    // The preview each card shows, so a reload gives a card a new image only when its preview changed.
    private readonly Dictionary<Guid, Uri> _previewUrisById = [];
    private List<ModCard> _allCards = [];
    // Why the last load shows no mods although there may be some (still looking for the mod server, not connected,
    // reading failed), or null when it read the catalog.
    private string? _unavailableText;
    private string _emptyText = DisplayableText.ModList.Loading;

    /// <summary>
    /// The cards that pass the search and the filters.
    /// </summary>
    public ObservableCollection<ModCard> Cards => _filteredCards.Items;

    public ModFilters Filters { get; }

    /// <summary>
    /// What to show instead of the cards when there are none: still loading, not connected, reading failed, no mods at
    /// all, or no mods matching the filters.
    /// </summary>
    public string EmptyText
    {
        get => _emptyText;
        private set => SetProperty(ref _emptyText, value);
    }

    /// <summary>
    /// Read the mod server's catalog and show it, for when the page appears.
    /// </summary>
    public ICommand LoadCommand { get; }

    /// <summary>
    /// Open the details of the card it is given.
    /// </summary>
    public ICommand OpenModCommand { get; }

    public ICommand OpenImportCommand { get; }

    public ModLibraryViewModel(
        ModCatalogClient modCatalogClient,
        DesktopApiDiscovery discovery,
        ModSearch modSearch,
        INavigationService navigationService,
        ModDetailsViewModel modDetailsViewModel,
        SectionNavigator sectionNavigator,
        IEventBus eventBus,
        IErrorReporter errorReporter,
        ICommandFailureHandler commandFailureHandler)
        : base(errorReporter, commandFailureHandler)
    {
        _modCatalogClient = modCatalogClient;
        _discovery = discovery;
        _modSearch = modSearch;
        _navigationService = navigationService;
        _modDetailsViewModel = modDetailsViewModel;

        Filters = new ModFilters(modSearch, errorReporter);
        Filters.Changed += OnFiltersChanged;
        LoadCommand = CreateAsyncCommand("Loading the mod library", LoadAsync);
        OpenModCommand = CreateAsyncCommand<ModCard>("Opening the mod details", OpenModAsync);
        OpenImportCommand = CreateAsyncCommand("Opening the import", () => sectionNavigator.ShowAsync(DesktopSection.Import));

        // The view model lives as long as the app, so the subscriptions are never removed.
        eventBus.Subscribe<ApiDiscoveryStateChanged>(OnApiDiscoveryStateChanged, EventDelivery.OnMainThread);
        eventBus.Subscribe<ModsUploaded>(OnModsUploaded, EventDelivery.OnMainThread);
        eventBus.Subscribe<ModEdited>(OnModEdited, EventDelivery.OnMainThread);
        eventBus.Subscribe<ModCopied>(OnModCopied, EventDelivery.OnMainThread);
        eventBus.Subscribe<ModDeleted>(OnModDeleted, EventDelivery.OnMainThread);
    }

    /// <summary>
    /// Read the mod server's catalog and show it, keeping the search and the filters.
    /// </summary>
    public async Task LoadAsync()
    {
        MainThreadGuard.ThrowIfNotOnMainThread();

        // Loads can follow each other closely (the page shows as the mod server is found); one after the other, the last
        // read wins.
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

    private async Task ReadAndShowModsAsync()
    {
        DiscoveredApi? api = _discovery.Api;
        if (_discovery.State != ApiDiscoveryState.Found || api is null)
        {
            // While the mod server is looked for, the search's end loads the library again: until then the cards that
            // show stay, or the library says it is still loading.
            bool isSearching = _discovery.State != ApiDiscoveryState.NotFound;
            if (isSearching && _allCards.Count > 0)
                return;

            ShowUnavailable(isSearching ? DisplayableText.ModList.Loading : DisplayableText.DesktopLibrary.NotConnected);
            return;
        }

        IReadOnlyList<Mod> mods;
        try
        {
            mods = await _modCatalogClient.GetModsAsync(api);
        }
        catch (Exception exception) when (exception is HttpRequestException or TaskCanceledException or JsonException)
        {
            // Not "no mods": the library is empty because reading failed, and the page must not claim otherwise.
            ShowUnavailable(DisplayableText.DesktopLibrary.LoadFailed);
            return;
        }

        ShowMods(mods, api);
    }

    // A mod the library already has keeps its card, which updates itself; only a new mod gets a new card.
    private void ShowMods(IReadOnlyList<Mod> mods, DiscoveredApi api)
    {
        Dictionary<Guid, ModCard> cardsById = _allCards.ToDictionary(card => card.Id);
        _allCards = mods.Select(mod => ShowMod(mod, cardsById, api)).ToList();
        _unavailableText = null;

        HashSet<Guid> shownIds = _allCards.Select(card => card.Id).ToHashSet();
        IEnumerable<Guid> query =
            from id in _previewUrisById.Keys
            where !shownIds.Contains(id)
            select id;

        List<Guid> removedIds = query.ToList();

        foreach (Guid removedId in removedIds)
            _previewUrisById.Remove(removedId);

        Filters.ShowOptionsOf(_allCards);
        ApplyFilters();
    }

    // The filters keep their options and what was chosen, for when the mod server can be read again.
    private void ShowUnavailable(string unavailableText)
    {
        _allCards = [];
        _previewUrisById.Clear();
        _unavailableText = unavailableText;

        ApplyFilters();
    }

    private ModCard ShowMod(Mod mod, Dictionary<Guid, ModCard> cardsById, DiscoveredApi api)
    {
        if (cardsById.TryGetValue(mod.Id, out ModCard? card))
            card.Update(mod);
        else
            card = new ModCard(mod, _modSearch);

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

        Uri previewUri = _modCatalogClient.GetPreviewUri(api, card.Mod);
        if (_previewUrisById.TryGetValue(card.Id, out Uri? shownUri) && shownUri == previewUri)
            return;

        _previewUrisById[card.Id] = previewUri;
        card.ShowPreview(CreatePreviewSource(previewUri));
    }

    // Without MAUI's download cache: with it, a card that was filtered out and shown again stayed empty on Windows.
    private static ImageSource CreatePreviewSource(Uri previewUri) =>
        new UriImageSource { Uri = previewUri, CachingEnabled = false };

    private void OnFiltersChanged(object? sender, EventArgs eventArgs) =>
        ApplyFilters();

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
        EmptyText = _unavailableText ?? (_allCards.Count == 0 ? DisplayableText.ModList.NoMods : DisplayableText.ModList.NoMatches);
    }

    private async Task OpenModAsync(ModCard card)
    {
        Uri? previewUri = _previewUrisById.GetValueOrDefault(card.Id);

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

    // The deleted mod's card goes.
    private Task OnModDeleted(ModDeleted deletion) =>
        LoadAsync();

    // While the mod server is searched for again, the cards stay; they change once it is found or not.
    private async Task OnApiDiscoveryStateChanged(ApiDiscoveryStateChanged discoveryChange)
    {
        if (discoveryChange.State is ApiDiscoveryState.Found or ApiDiscoveryState.NotFound)
            await LoadAsync();
    }
}
