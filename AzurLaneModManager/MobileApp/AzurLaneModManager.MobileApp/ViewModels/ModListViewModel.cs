using System.Collections.ObjectModel;
using System.Diagnostics.CodeAnalysis;
using System.Windows.Input;
using AzurLaneModManager.DisplayedTexts;
using AzurLaneModManager.Events;
using AzurLaneModManager.MobileApp.ModInstall;
using AzurLaneModManager.MobileApp.ModSync;
using AzurLaneModManager.MobileApp.ShizukuAccess.Connection;
using AzurLaneModManager.Mods;
using AzurLaneModManager.Mods.Data;
using AzurLaneModManager.Mvvm;
using AzurLaneModManager.Ui;
using AzurLaneModManager.Ui.Services;
using AzurLaneModManager.Ui.Theme;
using AzurLaneModManager.Ui.ViewModels;

namespace AzurLaneModManager.MobileApp.ViewModels;

/// <summary>
/// The mod list: every mod in the local catalog with its install status, narrowed down by a text search and by
/// state, type and subtype filters that apply as soon as they change. Each filter is a button that opens a popup with
/// its options.
/// </summary>
public sealed class ModListViewModel : ViewModelBase
{
    private readonly ModCatalogStore _modCatalogStore;
    private readonly ModInstaller _modInstaller;
    private readonly LocalModStorage _localModStorage;
    private readonly IGameLauncher _gameLauncher;
    private readonly ModInstallActions _modInstallActions;
    private readonly INavigationService _navigationService;
    private readonly ModDetailsViewModel _modDetailsViewModel;
    private readonly ShizukuService _shizukuService;
    private readonly ModSearch _modSearch;
    private readonly RelayCommand _selectChipCommand;
    private readonly AsyncRelayCommand _openDetailsCommand;
    private readonly SemaphoreSlim _loadLock = new(1, 1);
    private List<ModListItem> _allItems = [];
    private string _searchText = string.Empty;
    private FilterChip _selectedStateChip;
    private FilterChip _selectedTypeChip;
    private FilterChip _selectedSubTypeChip;
    private IList<FilterChip> _typeChips = [];
    private IList<FilterChip> _subTypeChips = [];
    private bool _isChooserOpen;
    private string _chooserTitle = string.Empty;
    private IList<FilterChip> _chooserChips = [];
    private string _resultSummary = string.Empty;
    private string _emptyText = DisplayableText.ModList.Loading;
    // The last check of the installed mods could not reach the game's files, so every card says its state is not known.
    private bool _isInstallStateUnknown;

    public ObservableCollection<ModListItem> Items { get; } = [];

    /// <summary>
    /// "All states" followed by the statuses in alphabetical order, so a new status appears in it by itself. The two
    /// that last only a moment (<see cref="ModListStatus.Installing"/>, <see cref="ModListStatus.Uninstalling"/>) are
    /// left out.
    /// </summary>
    public IList<FilterChip> StateChips { get; }

    public FilterChip SelectedStateChip
    {
        get => _selectedStateChip;
        private set
        {
            if (SetProperty(ref _selectedStateChip, value))
                OnPropertyChanged(nameof(StateFilterText));
        }
    }

    public FilterChip SelectedTypeChip => _selectedTypeChip;

    public FilterChip SelectedSubTypeChip => _selectedSubTypeChip;

    // The three filter buttons share the width of a narrow (portrait) screen, so while nothing is chosen a button shows
    // the short name of its filter ("State") instead of the long "All states" option; the popup still says "All ...".

    /// <summary>
    /// The state filter's button text: what is chosen, for example "Installed", or "State" while nothing is.
    /// </summary>
    public string StateFilterText => _selectedStateChip.Value is null ? DisplayableText.ModList.StateFilter : _selectedStateChip.Label;

    /// <summary>
    /// The type filter's button text, for example "skin", or "Type" while nothing is chosen.
    /// </summary>
    public string TypeFilterText => _selectedTypeChip.Value is null ? DisplayableText.ModList.TypeFilter : _selectedTypeChip.Label;

    /// <summary>
    /// The subtype filter's button text, for example "live2d", or "Subtype" while nothing is chosen.
    /// </summary>
    public string SubTypeFilterText => _selectedSubTypeChip.Value is null ? DisplayableText.ModList.SubTypeFilter : _selectedSubTypeChip.Label;

    public string SearchText
    {
        get => _searchText;
        set
        {
            if (SetProperty(ref _searchText, value ?? string.Empty))
                ApplyFilters();
        }
    }

    /// <summary>
    /// Whether the popup with a filter's options is showing.
    /// </summary>
    public bool IsChooserOpen
    {
        get => _isChooserOpen;
        private set => SetProperty(ref _isChooserOpen, value);
    }

    public string ChooserTitle
    {
        get => _chooserTitle;
        private set => SetProperty(ref _chooserTitle, value);
    }

    /// <summary>
    /// The options the popup shows.
    /// </summary>
    public IList<FilterChip> ChooserChips
    {
        get => _chooserChips;
        private set => SetProperty(ref _chooserChips, value);
    }

    /// <summary>
    /// For example "3 of 5 mods".
    /// </summary>
    public string ResultSummary
    {
        get => _resultSummary;
        private set => SetProperty(ref _resultSummary, value);
    }

    /// <summary>
    /// What to show instead of the list when it is empty: still loading, no mods at all, or no mods matching the filters.
    /// </summary>
    public string EmptyText
    {
        get => _emptyText;
        private set => SetProperty(ref _emptyText, value);
    }

    /// <summary>
    /// Open the popup with the options of the state, type or subtype filter.
    /// </summary>
    public ICommand OpenStateChooserCommand { get; }

    public ICommand OpenTypeChooserCommand { get; }

    public ICommand OpenSubTypeChooserCommand { get; }

    /// <summary>
    /// Close the popup without choosing.
    /// </summary>
    public ICommand CloseChooserCommand { get; }

    /// <summary>
    /// Read the local catalog and show it (<see cref="LoadAsync"/>), for when the page appears.
    /// </summary>
    public ICommand LoadCommand { get; }

    /// <summary>
    /// Compare the game's files with the installed mods and mark the ones the game has changed (<see cref="ModInstaller.VerifyInstalledAsync"/>).
    /// </summary>
    public ICommand VerifyInstalledCommand { get; }

    public ModListViewModel(ModCatalogStore modCatalogStore, ModInstaller modInstaller, LocalModStorage localModStorage, IGameLauncher gameLauncher, ModInstallActions modInstallActions, INavigationService navigationService, ModDetailsViewModel modDetailsViewModel, ShizukuService shizukuService, ModSearch modSearch, IEventBus eventBus, IErrorReporter errorReporter, ICommandFailureHandler commandFailureHandler) : base(errorReporter, commandFailureHandler)
    {
        _modCatalogStore = modCatalogStore;
        _modInstaller = modInstaller;
        _localModStorage = localModStorage;
        _gameLauncher = gameLauncher;
        _modInstallActions = modInstallActions;
        _navigationService = navigationService;
        _modDetailsViewModel = modDetailsViewModel;
        _shizukuService = shizukuService;
        _modSearch = modSearch;

        // The service and this view model live as long as the app, so the subscription is never removed.
        _shizukuService.StateChanged += OnShizukuStateChanged;

        // A sync that ended may have added, changed or removed mods, so the list shows them without being reopened.
        eventBus.Subscribe<SyncStateChanged>(OnSyncStateChanged, EventDelivery.OnMainThread);

        // An install that changed what a mod is shows at once, and while something is being done to a mod its card says what.
        eventBus.Subscribe<ModInstallStateChanged>(OnModInstallStateChanged, EventDelivery.OnMainThread);
        eventBus.Subscribe<ModInstallProgressChanged>(OnModInstallProgressChanged, EventDelivery.OnMainThread);

        _selectChipCommand = CreateCommand<FilterChip>("Choosing a filter option", SelectChooserChip);
        OpenStateChooserCommand = CreateCommand("Opening the state filter", OpenStateChooser);
        OpenTypeChooserCommand = CreateCommand("Opening the type filter", OpenTypeChooser);
        OpenSubTypeChooserCommand = CreateCommand("Opening the subtype filter", OpenSubTypeChooser);
        CloseChooserCommand = CreateCommand("Closing the filter popup", CloseChooser);
        LoadCommand = CreateAsyncCommand("Loading the mod list", LoadAsync);
        VerifyInstalledCommand = CreateAsyncCommand("Checking the installed mods", VerifyInstalledAsync);
        _openDetailsCommand = CreateAsyncCommand<ModListItem>("Opening the mod details", OpenDetailsAsync);

        FilterChip allStatesChip = new(DisplayableText.ModList.AllStates, null, AppColors.FilterAll, _selectChipCommand) { IsSelected = true };
        List<FilterChip> stateChips = [allStatesChip];

        // Installing and uninstalling last only a moment, so they are no use to filter on.
        IEnumerable<ModListStatus> query =
            from status in Enum.GetValues<ModListStatus>()
            where status != ModListStatus.Installing
            where status != ModListStatus.Uninstalling
            select status;

        stateChips.AddRange(query
            .OrderBy(status => status.ToLabel(), StringComparer.OrdinalIgnoreCase)
            .Select(status => new FilterChip(status.ToLabel(), status, status.ToColor(), _selectChipCommand)));
        StateChips = stateChips;
        _selectedStateChip = allStatesChip;

        UpdateValueFilters();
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
        _allItems = mods.Select(mod => ShowMod(mod, itemsById, isGameInstalled)).ToList();
        UpdateValueFilters();
        ApplyFilters();

        Task<IReadOnlyList<Mod>> GetModsAsync() =>
            _modCatalogStore.GetModsAsync();
    }

    private void OpenStateChooser() =>
        OpenChooser(DisplayableText.ModList.StateFilter, StateChips);

    private void OpenTypeChooser() =>
        OpenChooser(DisplayableText.ModList.TypeFilter, _typeChips);

    private void OpenSubTypeChooser() =>
        OpenChooser(DisplayableText.ModList.SubTypeFilter, _subTypeChips);

    private void CloseChooser() =>
        IsChooserOpen = false;

    // Choose an option in the popup: the filter changes at once and the popup closes.
    private void SelectChooserChip(FilterChip chip)
    {
        if (StateChips.Contains(chip))
            SelectStateChip(chip);
        else if (_subTypeChips.Contains(chip))
            SelectSubTypeChip(chip);
        else
            SelectTypeChip(chip);

        CloseChooser();
    }

    private async Task OnSyncStateChanged(SyncStateChanged syncChange)
    {
        if (syncChange.Status.State is not (ModSyncState.Synced or ModSyncState.Failed))
            return;

        await LoadAsync();
    }

    // The check stays quiet when it cannot reach the game's files: the cards then say their state is not known, until a
    // check succeeds.
    private async Task VerifyInstalledAsync()
    {
        InstalledModsCheckResult result = await _modInstaller.VerifyInstalledAsync();

        ShowInstallStateUnknown(result == InstalledModsCheckResult.GameFilesUnreachable);
    }

    // Without Shizuku the game's files cannot be reached, so the cards say their state is not known at once, without a
    // check. Once it is ready again, the check runs, so the cards show their state without the library being opened again.
    private void OnShizukuStateChanged(object? sender, EventArgs eventArgs)
    {
        if (_shizukuService.State != ShizukuState.Ready)
            ShowInstallStateUnknown(true);
        else if (_isInstallStateUnknown)
            VerifyInstalledCommand.Execute(null);
    }

    private void ShowInstallStateUnknown(bool isInstallStateUnknown)
    {
        _isInstallStateUnknown = isInstallStateUnknown;
        foreach (ModListItem item in _allItems)
            item.SetInstallStateUnknown(_isInstallStateUnknown);

        ApplyFilters();
    }

    private async Task OnModInstallStateChanged(ModInstallStateChanged change) =>
        await LoadAsync();

    private void OnModInstallProgressChanged(ModInstallProgressChanged progress) =>
        _allItems.FirstOrDefault(item => item.Id == progress.ModId)?.SetActivity(progress.Activity);

    // Tapping a card swaps the mod between installed and not installed, with no question asked. What stops that (the mod is not
    // fully on the phone, it overlaps an installed mod, writing failed) is shown in the mod's details, which open on the problem.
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
    }

    // A mod the list already has keeps its card, which updates itself; only a new mod gets a new card.
    private ModListItem ShowMod(Mod mod, Dictionary<Guid, ModListItem> itemsById, bool isGameInstalled)
    {
        _localModStorage.StampPreview(mod);
        string? previewPath = _localModStorage.FindPreview(mod);

        bool isFullySynced = _localModStorage.IsFullyPresent(mod);

        if (!itemsById.TryGetValue(mod.Id, out ModListItem? item))
            return CreateModListItem(mod, previewPath, isFullySynced, isGameInstalled);

        item.Update(mod, previewPath, isFullySynced);
        item.SetGameInstalled(isGameInstalled);
        item.SetInstallStateUnknown(_isInstallStateUnknown);

        return item;
    }

    // Each card gets its own tap command, so installing or removing one mod cannot be started again for that same
    // card (still an AsyncRelayCommand, so it disables itself while running) without blocking every other card too.
    // The command also will not run while the card shows the game as not installed (the UI's own defence; ModInstaller
    // checks this again itself regardless, since this command is not the only way to reach it - see ModDetailsViewModel).
    private ModListItem CreateModListItem(Mod mod, string? previewPath, bool isFullySynced, bool isGameInstalled)
    {
        ModListItem item = null!;
        AsyncRelayCommand cardTapCommand = CreateAsyncCommand("Installing or removing a mod", () => SelectModAsync(item), () => item.IsGameInstalled);
        item = new ModListItem(mod, previewPath, isFullySynced, cardTapCommand, _openDetailsCommand, _modSearch);
        item.SetGameInstalled(isGameInstalled);
        item.SetInstallStateUnknown(_isInstallStateUnknown);

        return item;
    }

    // An "all" chip followed by a chip for every value, in alphabetical order, with the previously chosen value kept
    // selected when it still exists.
    private static (List<FilterChip> Chips, FilterChip SelectedChip) BuildValueChips(string allLabel, IEnumerable<string?> values, string? selectedValue, Func<string, Color> colorFor, ICommand selectCommand)
    {
        IEnumerable<string> query =
            from value in values
            where !string.IsNullOrEmpty(value)
            select value!;

        List<string> distinctValues = query
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .OrderBy(value => value, StringComparer.OrdinalIgnoreCase)
            .ToList();

        FilterChip allChip = new(allLabel, null, AppColors.FilterAll, selectCommand);
        List<FilterChip> chips = [allChip];
        chips.AddRange(distinctValues.Select(value => new FilterChip(value, value, colorFor(value), selectCommand)));

        FilterChip selectedChip = chips.FirstOrDefault(chip => chip.Value is string value && string.Equals(value, selectedValue, StringComparison.OrdinalIgnoreCase)) ?? allChip;
        selectedChip.IsSelected = true;

        return (chips, selectedChip);
    }

    private void OpenChooser(string title, IList<FilterChip> chips)
    {
        ChooserTitle = title;
        ChooserChips = chips;
        IsChooserOpen = true;
    }

    private void SelectStateChip(FilterChip chip)
    {
        foreach (FilterChip stateChip in StateChips)
            stateChip.IsSelected = stateChip == chip;

        SelectedStateChip = chip;
        ApplyFilters();
    }

    private void SelectTypeChip(FilterChip chip)
    {
        foreach (FilterChip typeChip in _typeChips)
            typeChip.IsSelected = typeChip == chip;

        _selectedTypeChip = chip;
        OnPropertyChanged(nameof(SelectedTypeChip));
        OnPropertyChanged(nameof(TypeFilterText));
        ApplyFilters();
    }

    private void SelectSubTypeChip(FilterChip chip)
    {
        foreach (FilterChip subTypeChip in _subTypeChips)
            subTypeChip.IsSelected = subTypeChip == chip;

        _selectedSubTypeChip = chip;
        OnPropertyChanged(nameof(SelectedSubTypeChip));
        OnPropertyChanged(nameof(SubTypeFilterText));
        ApplyFilters();
    }

    // Rebuilds the type and subtype options from the catalog, keeping what the user had chosen when it still exists.
    [MemberNotNull(nameof(_selectedTypeChip), nameof(_selectedSubTypeChip))]
    private void UpdateValueFilters()
    {
        // On the first call nothing is chosen yet.
        (_typeChips, _selectedTypeChip) = BuildValueChips(DisplayableText.ModList.AllTypes, _allItems.Select(item => item.Category), _selectedTypeChip?.Value as string, _ => AppColors.FilterAll, _selectChipCommand);
        (_subTypeChips, _selectedSubTypeChip) = BuildValueChips(DisplayableText.ModList.AllSubTypes, _allItems.Select(item => item.SubCategory), _selectedSubTypeChip?.Value as string, AppColors.ForSubType, _selectChipCommand);

        OnPropertyChanged(nameof(SelectedTypeChip));
        OnPropertyChanged(nameof(TypeFilterText));
        OnPropertyChanged(nameof(SelectedSubTypeChip));
        OnPropertyChanged(nameof(SubTypeFilterText));
    }

    private void ApplyFilters()
    {
        string searchText = _searchText.Trim();
        ModListStatus? selectedStatus = _selectedStateChip.Value as ModListStatus?;
        string? selectedType = _selectedTypeChip.Value as string;
        string? selectedSubType = _selectedSubTypeChip.Value as string;

        IEnumerable<ModListItem> query =
            from item in _allItems
            where _modSearch.Matches(item.SearchText, searchText)
            where selectedStatus is null || item.Status == selectedStatus
            where selectedType is null || string.Equals(item.Category, selectedType, StringComparison.OrdinalIgnoreCase)
            where selectedSubType is null || string.Equals(item.SubCategory, selectedSubType, StringComparison.OrdinalIgnoreCase)
            select item;

        List<ModListItem> matches = query.ToList();

        ShowMatches(matches);

        ResultSummary = matches.Count == _allItems.Count ? DisplayableText.ModList.ModCount(_allItems.Count) : DisplayableText.ModList.MatchCount(matches.Count, _allItems.Count);
        EmptyText = _allItems.Count == 0 ? DisplayableText.ModList.NoMods : DisplayableText.ModList.NoMatches;
    }

    // Changes the list in place instead of clearing and refilling it, so the page keeps its scroll position: a card that is
    // no longer shown is removed, a card that is new (or now matches) is inserted where it belongs, and every other card is
    // not touched (a card whose mod changed updates itself, see ModListItem.Update).
    private void ShowMatches(List<ModListItem> matches)
    {
        HashSet<ModListItem> shown = matches.ToHashSet();

        for (int index = Items.Count - 1; index >= 0; index--)
        {
            if (!shown.Contains(Items[index]))
                Items.RemoveAt(index);
        }

        for (int index = 0; index < matches.Count; index++)
        {
            if (index >= Items.Count || Items[index] != matches[index])
                Items.Insert(index, matches[index]);
        }

        while (Items.Count > matches.Count)
            Items.RemoveAt(Items.Count - 1);
    }
}
