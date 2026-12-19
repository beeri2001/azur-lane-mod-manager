using AzurLaneModManager.MobileApp.Services;
using AzurLaneModManager.MobileApp.ViewModels;

namespace AzurLaneModManager.MobileApp.Pages;

/// <summary>
/// The mod library: lists the mods in the local catalog and narrows them down with the search box and the filters.
/// The number of columns follows the card size the user chose (<see cref="ModCardSizeService"/>) and the page's width.
/// The favourites filter lies next to the search box, the other filters under it in portrait and next to it in landscape.
/// </summary>
public partial class ModListPage : ContentPage
{
    // In landscape the three filters together are this many times as wide as the search box.
    private const double LandscapeFilterBarShare = 1.5;

    private readonly ModListViewModel _viewModel;
    private readonly ModCardSizeService _modCardSizeService;
    private bool? _isLandscape;

    public ModListPage(ModListViewModel viewModel, ModCardSizeService modCardSizeService)
    {
        _viewModel = viewModel;
        _modCardSizeService = modCardSizeService;

        InitializeComponent();
        BindingContext = _viewModel;

        // The page lives as long as the app, and keeps its views while it is not shown.
        // By default the navigation page disconnects the handlers of a page it pops, and the library was built again on every visit: its list started at the top and
        //  loaded its pictures again.
        HandlerProperties.SetDisconnectPolicy(this, HandlerDisconnectPolicy.Manual);

        // The list builds its native layout with the span it has when it is attached, and Android can miss a span change made while the list is laying out (the cards then
        //  stay in two wide columns).
        // So the span is right from the start, worked out from the screen's width, and OnSizeAllocated normally finds nothing to change.
        DisplayInfo display = DeviceDisplay.Current.MainDisplayInfo;
        _itemsLayout.Span = _modCardSizeService.GetColumnCount(display.Width / display.Density);
    }

    protected override void OnSizeAllocated(double width, double height)
    {
        base.OnSizeAllocated(width, height);

        ShowColumnsFor(width);
    }

    // The card size may have been changed in the settings since the page last showed.
    protected override void OnAppearing()
    {
        base.OnAppearing();

        ShowColumnsFor(Width);
        _viewModel.OpenCommand.Execute(null);
    }

    /// <summary>
    /// While a filter's popup is open, the back button closes it instead of leaving the page.
    /// </summary>
    protected override bool OnBackButtonPressed()
    {
        if (!_viewModel.Filters.Chooser.IsOpen)
            return base.OnBackButtonPressed();

        _viewModel.Filters.Chooser.Close();
        return true;
    }

    private void OnPageGridSizeChanged(object? sender, EventArgs eventArgs)
    {
        double width = PageGrid.Width;
        double height = PageGrid.Height;
        if (width <= 0 || height <= 0)
            return;

        bool isLandscape = width > height;
        if (_isLandscape == isLandscape)
            return;

        _isLandscape = isLandscape;
        if (isLandscape)
            PlaceFiltersNextToSearchBox();
        else
            PlaceFiltersUnderSearchBox();
    }

    // Portrait: the search box with the favourites filter, the three other filters under them.
    private void PlaceFiltersUnderSearchBox()
    {
        HeaderGrid.ColumnDefinitions = new ColumnDefinitionCollection(
            new ColumnDefinition(GridLength.Star),
            new ColumnDefinition(GridLength.Auto));
        HeaderGrid.RowDefinitions = new RowDefinitionCollection(
            new RowDefinition(GridLength.Auto),
            new RowDefinition(GridLength.Auto));

        Grid.SetRow(SearchBox, 0);
        Grid.SetColumn(SearchBox, 0);
        Grid.SetRow(FilterBar, 1);
        Grid.SetColumn(FilterBar, 0);
        Grid.SetColumnSpan(FilterBar, 2);
    }

    // Landscape: one row, so the height is for the cards.
    // The three filters together get more width than the search box.
    private void PlaceFiltersNextToSearchBox()
    {
        HeaderGrid.ColumnDefinitions = new ColumnDefinitionCollection(
            new ColumnDefinition(GridLength.Star),
            new ColumnDefinition(GridLength.Auto),
            new ColumnDefinition(new GridLength(LandscapeFilterBarShare, GridUnitType.Star)));
        HeaderGrid.RowDefinitions = new RowDefinitionCollection(new RowDefinition(GridLength.Auto));

        Grid.SetRow(SearchBox, 0);
        Grid.SetColumn(SearchBox, 0);
        Grid.SetRow(FilterBar, 0);
        Grid.SetColumn(FilterBar, 2);
        Grid.SetColumnSpan(FilterBar, 1);
    }

    // As many columns as the chosen card size gives at this width.
    private void ShowColumnsFor(double width)
    {
        if (width <= 0)
            return;

        int columnCount = _modCardSizeService.GetColumnCount(width);
        if (columnCount == _itemsLayout.Span)
            return;

        // The change is made after the layout pass that is running, not inside it.
        Dispatcher.Dispatch(() => _itemsLayout.Span = columnCount);
    }
}
