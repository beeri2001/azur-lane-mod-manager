using System.Collections.ObjectModel;
using System.Diagnostics.CodeAnalysis;
using System.Windows.Input;
using AzurLaneModManager.Core.Events;
using AzurLaneModManager.Core.Mods;
using AzurLaneModManager.Data;
using AzurLaneModManager.MobileApp.Events;
using AzurLaneModManager.MobileApp.Services;
using AzurLaneModManager.MobileApp.Theme;
using AzurLaneModManager.Mvvm;

namespace AzurLaneModManager.MobileApp.ViewModels;

/// <summary>
/// The mod list: every mod in the local catalog with its install status, narrowed down by a text search and by
/// state, type and subtype filters that apply as soon as they change. Each filter is a button that opens a popup with
/// its options.
/// </summary>
public sealed class ModListViewModel : ViewModelBase
{
    private const string StateTitle = "State";
    private const string TypeTitle = "Type";
    private const string SubTypeTitle = "Subtype";
    private const string AllStatesLabel = "All states";
    private const string AllTypesLabel = "All types";
    private const string AllSubTypesLabel = "All subtypes";
    private const string NoModsText = "No mods in the library yet.";
    private const string NoMatchesText = "No mods match the filters.";
    private const string LoadingText = "Loading mods...";
    private const string LoadFailedText = "The mod library could not be read.";

    private readonly ModCatalogStore _modCatalogStore;
    private readonly RelayCommand _selectChipCommand;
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
    private string _emptyText = LoadingText;

    public ObservableCollection<ModListItem> Items { get; } = [];

    /// <summary>
    /// "All states" followed by every status in alphabetical order, so a new status appears in it by itself.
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
    public string StateFilterText => _selectedStateChip.Value is null ? StateTitle : _selectedStateChip.Label;

    /// <summary>
    /// The type filter's button text, for example "skin", or "Type" while nothing is chosen.
    /// </summary>
    public string TypeFilterText => _selectedTypeChip.Value is null ? TypeTitle : _selectedTypeChip.Label;

    /// <summary>
    /// The subtype filter's button text, for example "live2d", or "Subtype" while nothing is chosen.
    /// </summary>
    public string SubTypeFilterText => _selectedSubTypeChip.Value is null ? SubTypeTitle : _selectedSubTypeChip.Label;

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

    public ModListViewModel(ModCatalogStore modCatalogStore, IEventBus eventBus, IErrorReporter errorReporter) : base(errorReporter)
    {
        _modCatalogStore = modCatalogStore;

        // A sync that ended may have added, changed or removed mods, so the list shows them without being reopened.
        eventBus.Subscribe<SyncStateChanged>(OnSyncStateChanged, EventDelivery.OnMainThread);

        _selectChipCommand = CreateCommand<FilterChip>("Choosing a filter option", SelectChooserChip);
        OpenStateChooserCommand = CreateCommand("Opening the state filter", OpenStateChooser);
        OpenTypeChooserCommand = CreateCommand("Opening the type filter", OpenTypeChooser);
        OpenSubTypeChooserCommand = CreateCommand("Opening the subtype filter", OpenSubTypeChooser);
        CloseChooserCommand = CreateCommand("Closing the filter popup", CloseChooser);
        LoadCommand = CreateAsyncCommand("Loading the mod list", LoadAsync);

        FilterChip allStatesChip = new(AllStatesLabel, null, AppColors.FilterAll, _selectChipCommand) { IsSelected = true };
        List<FilterChip> stateChips = [allStatesChip];
        stateChips.AddRange(Enum.GetValues<ModListStatus>()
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

        IReadOnlyList<Mod> mods;
        try
        {
            mods = await Task.Run(GetModsAsync);
        }
        catch (Exception)
        {
            // Not "no mods": the list is empty because reading failed, and the page must not claim otherwise.
            EmptyText = LoadFailedText;
            throw;
        }

        Dictionary<Guid, ModListItem> itemsById = _allItems.ToDictionary(item => item.Id);
        _allItems = mods.Select(mod => ShowMod(mod, itemsById)).ToList();
        UpdateValueFilters();
        ApplyFilters();

        Task<IReadOnlyList<Mod>> GetModsAsync() =>
            _modCatalogStore.GetModsAsync();
    }

    private void OpenStateChooser() =>
        OpenChooser(StateTitle, StateChips);

    private void OpenTypeChooser() =>
        OpenChooser(TypeTitle, _typeChips);

    private void OpenSubTypeChooser() =>
        OpenChooser(SubTypeTitle, _subTypeChips);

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
        if (syncChange.State is not (ModSyncState.Synced or ModSyncState.Failed))
            return;

        await LoadAsync();
    }

    // A mod the list already has keeps its card, which updates itself; only a new mod gets a new card.
    private static ModListItem ShowMod(Mod mod, Dictionary<Guid, ModListItem> itemsById)
    {
        LocalModStorage.StampPreview(mod);
        string? previewPath = LocalModStorage.FindPreview(mod);

        if (!itemsById.TryGetValue(mod.Id, out ModListItem? item))
            return new ModListItem(mod, previewPath);

        item.Update(mod, previewPath);

        return item;
    }

    // An "all" chip followed by a chip for every value, in alphabetical order, with the previously chosen value kept
    // selected when it still exists.
    private static (List<FilterChip> Chips, FilterChip SelectedChip) BuildValueChips(string allLabel, IEnumerable<string?> values, string? selectedValue, Func<string, Color> colorFor, ICommand selectCommand)
    {
        List<string> distinctValues = values
            .Where(value => !string.IsNullOrEmpty(value))
            .Select(value => value!)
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
        (_typeChips, _selectedTypeChip) = BuildValueChips(AllTypesLabel, _allItems.Select(item => item.Category), _selectedTypeChip?.Value as string, _ => AppColors.FilterAll, _selectChipCommand);
        (_subTypeChips, _selectedSubTypeChip) = BuildValueChips(AllSubTypesLabel, _allItems.Select(item => item.SubCategory), _selectedSubTypeChip?.Value as string, AppColors.ForSubType, _selectChipCommand);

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

        List<ModListItem> matches = _allItems
            .Where(item => ModSearch.Matches(item.SearchText, searchText))
            .Where(item => selectedStatus is null || item.Status == selectedStatus)
            .Where(item => selectedType is null || string.Equals(item.Category, selectedType, StringComparison.OrdinalIgnoreCase))
            .Where(item => selectedSubType is null || string.Equals(item.SubCategory, selectedSubType, StringComparison.OrdinalIgnoreCase))
            .ToList();

        ShowMatches(matches);

        ResultSummary = matches.Count == _allItems.Count ? $"{_allItems.Count} mods" : $"{matches.Count} of {_allItems.Count} mods";
        EmptyText = _allItems.Count == 0 ? NoModsText : NoMatchesText;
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
