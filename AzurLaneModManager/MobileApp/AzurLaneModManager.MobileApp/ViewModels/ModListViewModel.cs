using System.Collections.ObjectModel;
using System.Windows.Input;
using AzurLaneModManager.DisplayedTexts;
using AzurLaneModManager.Events;
using AzurLaneModManager.MobileApp.ModInstall;
using AzurLaneModManager.MobileApp.ModSync;
using AzurLaneModManager.MobileApp.Services;
using AzurLaneModManager.ModGroups;
using AzurLaneModManager.Mods;
using AzurLaneModManager.Mods.Data;
using AzurLaneModManager.Mvvm;
using AzurLaneModManager.ShipsAndCharacters;
using AzurLaneModManager.Ui;
using AzurLaneModManager.Ui.Services;
using AzurLaneModManager.Ui.ViewModels;

namespace AzurLaneModManager.MobileApp.ViewModels;

/// <summary>
/// The mod list: every mod in the local catalog with its install status, narrowed down by a text search and by favourites, state, type and subtype filters that apply as soon
///  as they change.
/// Each filter but the favourites is a button that opens a popup with its options.
/// </summary>
public sealed class ModListViewModel : ViewModelBase
{
    private readonly ModCatalogStore _modCatalogStore;
    private readonly ModInstaller _modInstaller;
    private readonly LocalModStorage _localModStorage;
    private readonly ModGroupService _modGroupService;
    private readonly IGameLauncher _gameLauncher;
    private readonly ModInstallActions _modInstallActions;
    private readonly INavigationService _navigationService;
    private readonly ModDetailsViewModel _modDetailsViewModel;
    private readonly ModSearch _modSearch;
    private readonly ShipOrCharacterNameFormatter _shipOrCharacterNameFormatter;
    private readonly ModCategoryNamer _categoryNamer;
    private readonly AsyncRelayCommand _openDetailsCommand;
    private readonly SemaphoreSlim _loadLock = new(1, 1);
    private readonly FilteredItems<ModListItem> _filteredItems = new FilteredItems<ModListItem>();
    private List<ModListItem> _allItems = [];
    private string _emptyText = DisplayableText.ModList.Loading;
    // The last check of the installed mods could not reach the game's files, so every card says its state is not known.
    private bool _isInstallStateUnknown;
    // A mod's details page is open on top of the library, so the page appears again when it closes.
    private bool _isDetailsOpen;

    /// <summary>
    /// The cards that pass the search and the filters.
    /// </summary>
    public ObservableCollection<ModListItem> Items => _filteredItems.Items;

    /// <summary>
    /// The search, the favourites and the type and subtype filters, with the popup the state filter shares.
    /// </summary>
    public ModFilters Filters { get; }

    /// <summary>
    /// The cards' hearts, and what a change of the favourites has to say.
    /// </summary>
    public FavouritesViewModel Favourites { get; }

    /// <summary>
    /// "All states" followed by the statuses in alphabetical order, so a new status appears in it by itself.
    /// The two that last only a moment (<see cref="ModListStatus.Installing"/>, <see cref="ModListStatus.Uninstalling"/>) are left out.
    /// </summary>
    public ChipFilter StateFilter { get; }

    /// <summary>
    /// What to show instead of the list when it is empty: still loading, no mods at all, or no mods matching the filters.
    /// </summary>
    public string EmptyText
    {
        get => _emptyText;
        private set => SetProperty(ref _emptyText, value);
    }

    /// <summary>
    /// Read the local catalog and show it (<see cref="LoadAsync"/>), for when the page appears.
    /// The check of the installed mods runs with the app, not with the page (<see cref="InstalledModsCheckService"/>); the cards follow it through its events.
    /// Does nothing when the page appears because a mod's details page closed: what the user did there already updated the cards.
    /// </summary>
    public ICommand OpenCommand { get; }

    public ModListViewModel(ModCatalogStore modCatalogStore, ModInstaller modInstaller, LocalModStorage localModStorage, ModGroupService modGroupService, FavouritesViewModel favourites, IGameLauncher gameLauncher, ModInstallActions modInstallActions, INavigationService navigationService, ModDetailsViewModel modDetailsViewModel, InstalledModsCheckService installedModsCheckService, ModSearch modSearch, ShipOrCharacterNameFormatter shipOrCharacterNameFormatter, ModCategoryNamer categoryNamer, IEventBus eventBus, IErrorReporter errorReporter, ICommandFailureHandler commandFailureHandler) : base(errorReporter, commandFailureHandler)
    {
        _modCatalogStore = modCatalogStore;
        _modInstaller = modInstaller;
        _localModStorage = localModStorage;
        _modGroupService = modGroupService;
        Favourites = favourites;
        _gameLauncher = gameLauncher;
        _modInstallActions = modInstallActions;
        _navigationService = navigationService;
        _modDetailsViewModel = modDetailsViewModel;
        _modSearch = modSearch;
        _shipOrCharacterNameFormatter = shipOrCharacterNameFormatter;
        _categoryNamer = categoryNamer;

        // While the game's files cannot be reached, every card says its state is not known, until a check succeeds.
        eventBus.Subscribe<InstallStateUnknownChanged>(OnInstallStateUnknownChanged, EventDelivery.OnMainThread);
        _isInstallStateUnknown = installedModsCheckService.IsInstallStateUnknown;

        // A sync that ended may have added, changed or removed mods, so the list shows them without being reopened.
        eventBus.Subscribe<SyncStateChanged>(OnSyncStateChanged, EventDelivery.OnMainThread);

        // An install that changed what a mod is shows at once, and while something is being done to a mod its card says what.
        eventBus.Subscribe<ModInstallStateChanged>(OnModInstallStateChanged, EventDelivery.OnMainThread);
        eventBus.Subscribe<ModInstallProgressChanged>(OnModInstallProgressChanged, EventDelivery.OnMainThread);

        // A heart changed here or on another device.
        eventBus.Subscribe<ModGroupsChanged>(OnModGroupsChanged, EventDelivery.OnMainThread);

        // The ships' names are on the cards and in what the search looks in.
        eventBus.Subscribe<ShipsAndCharactersChanged>(OnShipsAndCharactersChanged, EventDelivery.OnMainThread);

        OpenCommand = CreateAsyncCommand(DisplayableText.Actions.ModList.Open, OpenAsync);
        _openDetailsCommand = CreateAsyncCommand<ModListItem>(DisplayableText.Actions.ModList.OpenModDetails, OpenDetailsAsync);

        Filters = new ModFilters(modSearch, categoryNamer, errorReporter);
        Filters.Changed += OnFiltersChanged;
        StateFilter = new ChipFilter(DisplayableText.ModList.StateFilter, DisplayableText.ModList.AllStates, Filters.Chooser, errorReporter);
        StateFilter.SelectionChanged += OnFiltersChanged;

        // Installing and uninstalling last only a moment, so they are no use to filter on, and neither is Unknown: it is every mod's state while Shizuku is unavailable.
        IEnumerable<ModListStatus> query =
            from status in Enum.GetValues<ModListStatus>()
            where status != ModListStatus.Installing
            where status != ModListStatus.Uninstalling
            where status != ModListStatus.Unknown
            select status;

        StateFilter.ShowOptions(query
            .OrderBy(status => status.ToLabel(), StringComparer.OrdinalIgnoreCase)
            .Select(status => new FilterOption(status.ToLabel(), status, status.ToColor())));
    }

    /// <summary>
    /// Read the local catalog and show it, keeping the current search and filters.
    /// </summary>
    public async Task LoadAsync()
    {
        MainThreadGuard.ThrowIfNotOnMainThread();

        // An install reports every change of state, so loads follow each other closely; one after the other, the last read wins.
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
        IReadOnlyList<Mod> mods;
        try
        {
            mods = await Task.Run(GetModsAsync);
        }
        catch (Exception)
        {
            // Not "no mods": the list is empty because reading failed, and the page must not claim otherwise.
            EmptyText = DisplayableText.ModList.LoadFailed;
            throw;
        }

        bool isGameInstalled = _gameLauncher.IsInstalled;
        Dictionary<Guid, ModListItem> itemsById = _allItems.ToDictionary(item => item.Id);
        IEnumerable<ModListItem> itemQuery =
            from mod in mods
            select ShowMod(mod, itemsById, isGameInstalled);

        _allItems = itemQuery.ToList();

        IEnumerable<ModCard> cardQuery =
            from item in _allItems
            select item.Card;

        Filters.ShowOptionsOf(cardQuery.ToList());
        ShowFavourites();
        ApplyFilters();

        Task<IReadOnlyList<Mod>> GetModsAsync() =>
            _modCatalogStore.GetModsAsync();
    }

    // The cards' hearts and the filter's number, from the groups as the app read them last.
    private void ShowFavourites()
    {
        foreach (ModListItem item in _allItems)
            item.Card.IsFavourite = _modGroupService.IsFavourite(item.Id);

        Filters.ShowFavourites(_modGroupService.Favourites);
    }

    private void OnModGroupsChanged(ModGroupsChanged change)
    {
        ShowFavourites();
        ApplyFilters();
    }

    private void OnFiltersChanged(object? sender, EventArgs eventArgs) =>
        ApplyFilters();

    private async Task OnSyncStateChanged(SyncStateChanged syncChange)
    {
        if (syncChange.Status.State is not (ModSyncState.Synced or ModSyncState.Failed))
            return;

        await LoadAsync();
    }

    // Reading the whole library again while the details page slides out stopped the slide partway.
    private async Task OpenAsync()
    {
        if (_isDetailsOpen)
        {
            _isDetailsOpen = false;
            return;
        }

        await LoadAsync();
    }

    private void OnInstallStateUnknownChanged(InstallStateUnknownChanged change) =>
        ShowInstallStateUnknown(change.IsInstallStateUnknown);

    private void ShowInstallStateUnknown(bool isInstallStateUnknown)
    {
        _isInstallStateUnknown = isInstallStateUnknown;
        foreach (ModListItem item in _allItems)
            item.SetInstallStateUnknown(_isInstallStateUnknown);

        ApplyFilters();
    }

    private async Task OnModInstallStateChanged(ModInstallStateChanged change) =>
        await LoadAsync();

    // The installer publishes a mod's new state before it reports the work on that mod done, and the load that reads the new state is queued first.
    // So the card waits for that load, and when it can be tapped again, the tap goes by the mod's new state.
    // Every change waits its turn the same way, so they are shown in the order they came.
    private async Task OnModInstallProgressChanged(ModInstallProgressChanged progress)
    {
        await _loadLock.WaitAsync();
        try
        {
            _allItems.FirstOrDefault(item => item.Id == progress.ModId)?.SetActivity(progress.Activity);
        }
        finally
        {
            _loadLock.Release();
        }
    }

    // Tapping a card swaps the mod between installed and not installed, with no question asked.
    // What stops that (the mod is not fully on the phone, it overlaps an installed mod, writing failed) is shown in the mod's details, which open on the problem.
    private async Task SelectModAsync(ModListItem item)
    {
        ModInstallResult result = await _modInstallActions.ToggleAsync(item);

        if (result.Problem is not null)
            await ShowDetailsAsync(item, result.Problem);
    }

    private Task OpenDetailsAsync(ModListItem item) =>
        ShowDetailsAsync(item, null);

    private async Task ShowDetailsAsync(ModListItem item, ModInstallProblem? problem)
    {
        _modDetailsViewModel.Show(item, problem);
        await _navigationService.PushModalAsync<ModDetailsViewModel>();
        _isDetailsOpen = true;
    }

    // A mod the list already has keeps its card, which updates itself; only a new mod gets a new card.
    private ModListItem ShowMod(Mod mod, Dictionary<Guid, ModListItem> itemsById, bool isGameInstalled)
    {
        // The mod server has no new pictures or files for it, and its own may be deleted right now: the uninstall that removes it can run while this list is read.
        if (mod.InstallState is not null && mod.InstallState.IsDeletedOnModServer && itemsById.TryGetValue(mod.Id, out ModListItem? deletedItem))
        {
            deletedItem.UpdateState(mod);
            deletedItem.SetGameInstalled(isGameInstalled);
            deletedItem.SetInstallStateUnknown(_isInstallStateUnknown);
            return deletedItem;
        }

        _localModStorage.StampImages(mod);
        string? previewPath = _localModStorage.FindPreview(mod);
        string? cardImagePath = mod.HasCardImage ? _localModStorage.FindCardImage(mod) : null;

        bool isFullySynced = _localModStorage.IsFullyPresent(mod);

        if (!itemsById.TryGetValue(mod.Id, out ModListItem? item))
            return CreateModListItem(mod, previewPath, cardImagePath, isFullySynced, isGameInstalled);

        item.Update(mod, previewPath, cardImagePath, isFullySynced);
        item.SetGameInstalled(isGameInstalled);
        item.SetInstallStateUnknown(_isInstallStateUnknown);

        return item;
    }

    // Each card gets its own tap command, so installing or removing one mod cannot be started again for that same card (still an AsyncRelayCommand, so it disables
    //  itself while running) without blocking every other card too.
    // The command also will not run while the card shows the game as not installed (the UI's own defence; ModInstaller checks this again itself regardless, since this
    //  command is not the only way to reach it - see ModDetailsViewModel).
    // Nor while the library's check has yet to finish with the mod: the card would act on a state the check is about to change.
    private ModListItem CreateModListItem(Mod mod, string? previewPath, string? cardImagePath, bool isFullySynced, bool isGameInstalled)
    {
        ModListItem item = null!;
        AsyncRelayCommand cardTapCommand = CreateAsyncCommand(DisplayableText.Actions.ModInstall.InstallOrRemove, () => SelectModAsync(item), CanTap);
        item = new ModListItem(mod, previewPath, cardImagePath, isFullySynced, cardTapCommand, _openDetailsCommand, _modSearch, _shipOrCharacterNameFormatter, _categoryNamer);
        item.SetGameInstalled(isGameInstalled);
        item.SetInstallStateUnknown(_isInstallStateUnknown);
        // A card created while the check runs missed the report that it began, so it starts hidden and not tappable until its mod is checked.
        item.SetActivity(_modInstaller.GetActivity(mod.Id));

        return item;

        bool CanTap() =>
            item.IsGameInstalled && !item.IsBeingChecked;
    }

    private void OnShipsAndCharactersChanged(ShipsAndCharactersChanged change)
    {
        foreach (ModListItem item in _allItems)
            item.ShowShips();

        ApplyFilters();
    }

    private void ApplyFilters()
    {
        ModListStatus? selectedStatus = StateFilter.SelectedValue as ModListStatus?;

        IEnumerable<ModListItem> query =
            from item in _allItems
            where Filters.Matches(item.Card)
            where selectedStatus is null || item.HasStatus(selectedStatus.Value)
            select item;

        List<ModListItem> matches = query.ToList();

        // In place, so the page keeps its scroll position; a card whose mod changed updates itself (ModListItem.Update).
        _filteredItems.Show(matches);

        Filters.ShowResult(matches.Count, _allItems.Count);
        EmptyText = _allItems.Count == 0 ? DisplayableText.ModList.NoMods : DisplayableText.ModList.NoMatches;
    }
}
