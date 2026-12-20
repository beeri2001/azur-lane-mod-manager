using AzurLaneModManager.MobileApp.ViewModels;

namespace AzurLaneModManager.MobileApp.Pages;

/// <summary>
/// The home page.
/// Its two panels (the status cards, and the library tile with the game button) lie under each other in portrait and next to each other in landscape.
/// </summary>
public partial class MainPage : ContentPage
{
    // The page does not grow wider than this, so on a wide screen its content stays together in the middle.
    private const double PortraitMaximumWidth = 520;
    private const double LandscapeMaximumWidth = 960;
    // In landscape the status cards get a little more of the width than the library tile.
    private const double LandscapeStatusColumnShare = 1.15;

    private readonly MainViewModel _viewModel;
    private bool? _isLandscape;

    public MainPage(MainViewModel viewModel)
    {
        _viewModel = viewModel;

        InitializeComponent();
        BindingContext = _viewModel;
    }

    protected override void OnAppearing()
    {
        base.OnAppearing();

        _viewModel.AppearingCommand.Execute(null);
        _viewModel.ReportFinishedUpdateCommand.Execute(null);

        // Coming back from another app does not make the page appear again.
        Window.Resumed += OnWindowResumed;
    }

    protected override void OnDisappearing()
    {
        base.OnDisappearing();

        // A page that disappears because the app closes may have no window any more.
        Window?.Resumed -= OnWindowResumed;
        _viewModel.FavouritesInstall.ClearResult();
    }

    private void OnWindowResumed(object? sender, EventArgs eventArgs) =>
        _viewModel.RefreshSyncCard();

    // The scroll area's own size, not the page's: on a phone the page also holds the space kept free for the camera cutout and the system buttons.
    private void OnPageScrollViewSizeChanged(object? sender, EventArgs eventArgs)
    {
        double width = PageScrollView.Width;
        double height = PageScrollView.Height;
        if (width <= 0 || height <= 0)
            return;

        bool isLandscape = width > height;
        // At least as tall as the page, so the library tile reaches the bottom; taller content scrolls.
        RootGrid.MinimumHeightRequest = height;

        if (_isLandscape == isLandscape)
            return;

        _isLandscape = isLandscape;
        if (isLandscape)
            PlacePanelsNextToEachOther();
        else
            PlacePanelsUnderEachOther();
    }

    // Portrait: the status cards at the top, the library tile and the game button at the bottom, free space in between.
    private void PlacePanelsUnderEachOther()
    {
        RootGrid.MaximumWidthRequest = PortraitMaximumWidth;
        RootGrid.ColumnDefinitions = new ColumnDefinitionCollection(new ColumnDefinition(GridLength.Star));
        RootGrid.RowDefinitions = new RowDefinitionCollection(
            new RowDefinition(GridLength.Auto),
            new RowDefinition(GridLength.Star),
            new RowDefinition(GridLength.Auto));

        Grid.SetRow(StatusPanel, 0);
        Grid.SetColumn(StatusPanel, 0);
        Grid.SetRow(ActionPanel, 2);
        Grid.SetColumn(ActionPanel, 0);
    }

    // Landscape: the status cards on the left, only as tall as they need to be; the library tile fills the right.
    private void PlacePanelsNextToEachOther()
    {
        RootGrid.MaximumWidthRequest = LandscapeMaximumWidth;
        RootGrid.ColumnDefinitions = new ColumnDefinitionCollection(
            new ColumnDefinition(new GridLength(LandscapeStatusColumnShare, GridUnitType.Star)),
            new ColumnDefinition(GridLength.Star));
        RootGrid.RowDefinitions = new RowDefinitionCollection(new RowDefinition(GridLength.Star));

        Grid.SetRow(StatusPanel, 0);
        Grid.SetColumn(StatusPanel, 0);
        Grid.SetRow(ActionPanel, 0);
        Grid.SetColumn(ActionPanel, 1);
    }
}
