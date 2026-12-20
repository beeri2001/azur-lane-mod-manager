using System.Windows.Input;
using AzurLaneModManager.DisplayedTexts;
using AzurLaneModManager.Mods;
using AzurLaneModManager.Mods.Groups;
using AzurLaneModManager.Mvvm;
using AzurLaneModManager.Ui.Theme;

namespace AzurLaneModManager.Ui.ViewModels;

/// <summary>
/// What narrows a mod library down in both apps: a text search, the favourites and the type and subtype filters, which apply as soon as they change (<see cref="Changed"/>).
/// An app adds filters of its own to <see cref="Chooser"/>, the popup they share.
/// </summary>
public sealed class ModFilters : ObservableObject
{
    private readonly ModSearch _modSearch;
    private readonly ModCategoryNamer _categoryNamer;
    private string _searchText = string.Empty;
    private string _resultSummary = string.Empty;
    private string _favouritesText = string.Empty;
    private string _favouriteCountText = string.Empty;
    private bool _hasFavourites;
    private bool _showsOnlyFavourites;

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
    /// Whether the app knows the favourites, so the library can be narrowed down to them.
    /// </summary>
    public bool HasFavourites
    {
        get => _hasFavourites;
        private set => SetProperty(ref _hasFavourites, value);
    }

    /// <summary>
    /// The favourites filter's text: "Favourites · 12", with the group's own name.
    /// </summary>
    public string FavouritesText
    {
        get => _favouritesText;
        private set => SetProperty(ref _favouritesText, value);
    }

    /// <summary>
    /// Only the number of <see cref="FavouritesText"/>, next to the button's heart.
    /// </summary>
    public string FavouriteCountText
    {
        get => _favouriteCountText;
        private set => SetProperty(ref _favouriteCountText, value);
    }

    /// <summary>
    /// Whether only the favourites pass.
    /// </summary>
    public bool ShowsOnlyFavourites
    {
        get => _showsOnlyFavourites;
        private set => SetProperty(ref _showsOnlyFavourites, value);
    }

    public ICommand ToggleFavouritesCommand { get; }

    /// <summary>
    /// The search text, the favourites filter, the type or the subtype changed.
    /// </summary>
    public event EventHandler? Changed;

    public ModFilters(ModSearch modSearch, ModCategoryNamer categoryNamer, IErrorReporter errorReporter)
    {
        _modSearch = modSearch;
        _categoryNamer = categoryNamer;

        Chooser = new FilterChooser(errorReporter);
        TypeFilter = new ChipFilter(DisplayableText.ModList.TypeFilter, DisplayableText.ModList.AllTypes, Chooser, errorReporter);
        SubTypeFilter = new ChipFilter(DisplayableText.ModList.SubTypeFilter, DisplayableText.ModList.AllSubTypes, Chooser, errorReporter);
        ToggleFavouritesCommand = new RelayCommand(_ => ToggleFavourites(), null, errorReporter, DisplayableText.Actions.Filters.ToggleFavourites);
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
    /// Offer to show only <paramref name="favourites"/>, or no longer when the app does not know them (null).
    /// The cards say themselves whether they are one (<see cref="ModCard.IsFavourite"/>).
    /// </summary>
    public void ShowFavourites(ModGroup? favourites)
    {
        int modCount = favourites?.Members.Count ?? 0;
        FavouritesText = favourites is null ? string.Empty : DisplayableText.ModGroups.Filter(favourites.Name, modCount);
        FavouriteCountText = modCount.ToString();
        HasFavourites = favourites is not null;
        ShowsOnlyFavourites = ShowsOnlyFavourites && HasFavourites;
    }

    /// <summary>
    /// Whether <paramref name="card"/> passes the search, the favourites filter and the type and subtype filters.
    /// </summary>
    public bool Matches(ModCard card) =>
        (card.IsFavourite || !_showsOnlyFavourites)
            && _modSearch.Matches(card.SearchText, _searchText.Trim())
            && TypeFilter.Matches(card.Category)
            && SubTypeFilter.Matches(card.SubCategory);

    /// <summary>
    /// Say how many of the library's mods pass the filters.
    /// </summary>
    public void ShowResult(int matchCount, int modCount) =>
        ResultSummary = matchCount == modCount ? DisplayableText.ModList.ModCount(modCount) : DisplayableText.ModList.MatchCount(matchCount, modCount);

    private void ToggleFavourites()
    {
        ShowsOnlyFavourites = !ShowsOnlyFavourites;
        Changed?.Invoke(this, EventArgs.Empty);
    }

    private void OnFilterSelectionChanged(object? sender, EventArgs eventArgs) =>
        Changed?.Invoke(this, EventArgs.Empty);
}
