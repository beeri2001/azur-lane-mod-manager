using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Diagnostics.CodeAnalysis;
using System.Runtime.CompilerServices;
using AzurLaneModManager.Core.Mods;
using AzurLaneModManager.MobileApp.Data;
using AzurLaneModManager.MobileApp.Theme;

namespace AzurLaneModManager.MobileApp.ViewModels;

/// <summary>
/// The mod list: every mod in the local catalog with its install status, narrowed down by a text search and by
/// state and type filters that apply as soon as they change. Each filter is a button that opens a popup with its options.
/// </summary>
public sealed class ModListViewModel : INotifyPropertyChanged
{
    private const string StateTitle = "State";
    private const string TypeTitle = "Type";
    private const string AllStatesLabel = "All states";
    private const string AllTypesLabel = "All types";
    private const string NoModsText = "No mods in the library yet.";
    private const string NoMatchesText = "No mods match the filters.";

    private readonly ModCatalogStore _modCatalogStore;
    private List<ModListItem> _allItems = [];
    private string _searchText = string.Empty;
    private FilterChip _selectedStateChip;
    private FilterChip _selectedTypeChip;
    private IList<FilterChip> _typeChips = [];
    private bool _isChooserOpen;
    private string _chooserTitle = string.Empty;
    private IList<FilterChip> _chooserChips = [];
    private string _resultSummary = string.Empty;
    private string _emptyText = NoModsText;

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

    public FilterChip SelectedTypeChip
    {
        get => _selectedTypeChip;
        private set
        {
            if (SetProperty(ref _selectedTypeChip, value))
                OnPropertyChanged(nameof(TypeFilterText));
        }
    }

    /// <summary>
    /// The state filter's button text, for example "State: Installed".
    /// </summary>
    public string StateFilterText => $"{StateTitle}: {_selectedStateChip.Label}";

    /// <summary>
    /// The type filter's button text, for example "Type: loading-screen".
    /// </summary>
    public string TypeFilterText => $"{TypeTitle}: {_selectedTypeChip.Label}";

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
    /// What to show instead of the list when it is empty: no mods at all, or no mods matching the filters.
    /// </summary>
    public string EmptyText
    {
        get => _emptyText;
        private set => SetProperty(ref _emptyText, value);
    }

    public event PropertyChangedEventHandler? PropertyChanged;

    public ModListViewModel(ModCatalogStore modCatalogStore)
    {
        _modCatalogStore = modCatalogStore;

        FilterChip allStatesChip = new(AllStatesLabel, null, AppColors.FilterAll) { IsSelected = true };
        List<FilterChip> stateChips = [allStatesChip];
        stateChips.AddRange(Enum.GetValues<ModListStatus>()
            .OrderBy(status => status.ToLabel(), StringComparer.OrdinalIgnoreCase)
            .Select(status => new FilterChip(status.ToLabel(), status, status.ToColor())));
        StateChips = stateChips;
        _selectedStateChip = allStatesChip;

        UpdateTypeChips();
    }

    /// <summary>
    /// Read the local catalog and show it, keeping the current search and filters.
    /// </summary>
    public async Task LoadAsync()
    {
        MainThreadGuard.ThrowIfNotOnMainThread();

        IReadOnlyList<Mod> mods = await Task.Run(GetModsAsync);

        _allItems = mods.Select(CreateItem).ToList();
        UpdateTypeChips();
        ApplyFilters();

        Task<IReadOnlyList<Mod>> GetModsAsync() => _modCatalogStore.GetModsAsync();
    }

    public void OpenStateChooser()
    {
        OpenChooser(StateTitle, StateChips);
    }

    public void OpenTypeChooser()
    {
        OpenChooser(TypeTitle, _typeChips);
    }

    public void CloseChooser()
    {
        IsChooserOpen = false;
    }

    /// <summary>
    /// Choose an option in the popup: the filter changes at once and the popup closes.
    /// </summary>
    public void SelectChooserChip(FilterChip chip)
    {
        if (StateChips.Contains(chip))
            SelectStateChip(chip);
        else
            SelectTypeChip(chip);

        CloseChooser();
    }

    private static ModListItem CreateItem(Mod mod)
    {
        (ModListStatus status, string statusText) = DescribeStatus(mod.InstallState);

        return new ModListItem(mod.Name, mod.CharacterOrShip, mod.Category, DescribeMod(mod), status, statusText);
    }

    private static string DescribeMod(Mod mod)
    {
        string subject = string.IsNullOrEmpty(mod.CharacterOrShip) ? mod.Category : $"{mod.CharacterOrShip} ({mod.Category})";
        string fileCount = mod.Files.Count == 1 ? "1 file" : $"{mod.Files.Count} files";

        return $"{subject} - {fileCount}";
    }

    private static (ModListStatus Status, string Text) DescribeStatus(ModInstallState? installState)
    {
        if (installState is null)
            return (ModListStatus.NotInstalled, ModListStatus.NotInstalled.ToLabel());

        // These two need the user's attention, so they show even when the mod is also waiting to be applied.
        if (installState.Status == ModInstallStatus.BrokenInstall)
            return (ModListStatus.BrokenInstall, ModListStatus.BrokenInstall.ToLabel());

        if (installState.Status == ModInstallStatus.NoLongerApplied)
            return (ModListStatus.NoLongerApplied, ModListStatus.NoLongerApplied.ToLabel());

        // The card says which way the pending change goes; the filter treats both as "Pending".
        if (installState.IsPending)
            return (ModListStatus.Pending, installState.DesiredInstalled ? "Pending install" : "Pending removal");

        return installState.Status == ModInstallStatus.Installed
            ? (ModListStatus.Installed, ModListStatus.Installed.ToLabel())
            : (ModListStatus.NotInstalled, ModListStatus.NotInstalled.ToLabel());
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

        SelectedTypeChip = chip;
        ApplyFilters();
    }

    // Rebuilds the type options from the catalog and keeps the type the user had picked, if it still exists.
    [MemberNotNull(nameof(_selectedTypeChip))]
    private void UpdateTypeChips()
    {
        // On the first call there is no selected type chip yet.
        string? selectedType = _selectedTypeChip?.Value as string;

        List<string> types = _allItems
            .Select(item => item.Category)
            .Where(category => !string.IsNullOrEmpty(category))
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .OrderBy(category => category, StringComparer.OrdinalIgnoreCase)
            .ToList();

        FilterChip allTypesChip = new(AllTypesLabel, null, AppColors.FilterAll);
        List<FilterChip> typeChips = [allTypesChip];
        typeChips.AddRange(types.Select(type => new FilterChip(type, type, AppColors.ForType(type))));

        FilterChip selectedChip = typeChips.FirstOrDefault(chip => chip.Value is string type && string.Equals(type, selectedType, StringComparison.OrdinalIgnoreCase)) ?? allTypesChip;
        selectedChip.IsSelected = true;

        _typeChips = typeChips;
        _selectedTypeChip = selectedChip;
        OnPropertyChanged(nameof(SelectedTypeChip));
        OnPropertyChanged(nameof(TypeFilterText));
    }

    private void ApplyFilters()
    {
        string searchText = _searchText.Trim();
        ModListStatus? selectedStatus = _selectedStateChip.Value as ModListStatus?;
        string? selectedType = _selectedTypeChip.Value as string;

        List<ModListItem> matches = _allItems
            .Where(item => searchText.Length == 0 || item.SearchText.Contains(searchText, StringComparison.OrdinalIgnoreCase))
            .Where(item => selectedStatus is null || item.Status == selectedStatus)
            .Where(item => selectedType is null || string.Equals(item.Category, selectedType, StringComparison.OrdinalIgnoreCase))
            .ToList();

        Items.Clear();
        foreach (ModListItem match in matches)
            Items.Add(match);

        ResultSummary = matches.Count == _allItems.Count ? $"{_allItems.Count} mods" : $"{matches.Count} of {_allItems.Count} mods";
        EmptyText = _allItems.Count == 0 ? NoModsText : NoMatchesText;
    }

    private bool SetProperty<T>(ref T field, T value, [CallerMemberName] string? propertyName = null)
    {
        if (EqualityComparer<T>.Default.Equals(field, value))
            return false;

        field = value;
        OnPropertyChanged(propertyName);
        return true;
    }

    private void OnPropertyChanged(string? propertyName)
    {
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
    }
}
