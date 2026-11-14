using AzurLaneModManager.DisplayedTexts;
using AzurLaneModManager.Mods;
using AzurLaneModManager.Mvvm;
using AzurLaneModManager.Ui.Theme;

namespace AzurLaneModManager.Ui.ViewModels;

/// <summary>
/// What narrows a mod library down in both apps: a text search and the type and subtype filters, which apply as soon as they change (<see cref="Changed"/>).
/// An app adds filters of its own to <see cref="Chooser"/>, the popup they share.
/// </summary>
public sealed class ModFilters : ObservableObject
{
    private readonly ModSearch _modSearch;
    private readonly ModCategoryNamer _categoryNamer;
    private string _searchText = string.Empty;
    private string _resultSummary = string.Empty;

    /// <summary>
    /// The popup that shows a filter's options.
    /// </summary>
    public FilterChooser Chooser { get; }

    public ChipFilter TypeFilter { get; }

    public ChipFilter SubTypeFilter { get; }

    public string SearchText
    {
        get => _searchText;
        set
        {
            if (SetProperty(ref _searchText, value ?? string.Empty))
                Changed?.Invoke(this, EventArgs.Empty);
        }
    }

    /// <summary>
    /// For example "3 of 5 mods", as of the last <see cref="ShowResult"/>.
    /// </summary>
    public string ResultSummary
    {
        get => _resultSummary;
        private set => SetProperty(ref _resultSummary, value);
    }

    /// <summary>
    /// The search text, the type or the subtype changed.
    /// </summary>
    public event EventHandler? Changed;

    public ModFilters(ModSearch modSearch, ModCategoryNamer categoryNamer, IErrorReporter errorReporter)
    {
        _modSearch = modSearch;
        _categoryNamer = categoryNamer;

        Chooser = new FilterChooser(errorReporter);
        TypeFilter = new ChipFilter(DisplayableText.ModList.TypeFilter, DisplayableText.ModList.AllTypes, Chooser, errorReporter);
        SubTypeFilter = new ChipFilter(DisplayableText.ModList.SubTypeFilter, DisplayableText.ModList.AllSubTypes, Chooser, errorReporter);
        TypeFilter.SelectionChanged += OnFilterSelectionChanged;
        SubTypeFilter.SelectionChanged += OnFilterSelectionChanged;
    }

    /// <summary>
    /// Offer the types and subtypes these cards have, keeping what was chosen when it still exists.
    /// </summary>
    public void ShowOptionsOf(IReadOnlyCollection<ModCard> cards)
    {
        TypeFilter.ShowValues(cards.Select(card => card.Category), _categoryNamer.NameCategory, _ => AppColors.FilterAll);
        SubTypeFilter.ShowValues(cards.Select(card => card.SubCategory), _categoryNamer.NameSubCategory, AppColors.ForSubType);
    }

    /// <summary>
    /// Whether <paramref name="card"/> passes the search and the type and subtype filters.
    /// </summary>
    public bool Matches(ModCard card) =>
        _modSearch.Matches(card.SearchText, _searchText.Trim())
            && TypeFilter.Matches(card.Category)
            && SubTypeFilter.Matches(card.SubCategory);

    /// <summary>
    /// Say how many of the library's mods pass the filters.
    /// </summary>
    public void ShowResult(int matchCount, int modCount) =>
        ResultSummary = matchCount == modCount ? DisplayableText.ModList.ModCount(modCount) : DisplayableText.ModList.MatchCount(matchCount, modCount);

    private void OnFilterSelectionChanged(object? sender, EventArgs eventArgs) =>
        Changed?.Invoke(this, EventArgs.Empty);
}
