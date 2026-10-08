using AzurLaneModManager.MobileApp.ViewModels;

namespace AzurLaneModManager.MobileApp.Pages;

/// <summary>
/// The mod library: lists the mods in the local catalog and narrows them down with the search box and the filters.
/// </summary>
public partial class ModListPage : ContentPage
{
    private const double MinimumCardWidth = 180;
    private const int MinimumColumnCount = 2;

    private readonly ModListViewModel _viewModel;

    public ModListPage(ModListViewModel viewModel)
    {
        _viewModel = viewModel;

        InitializeComponent();
        BindingContext = _viewModel;

        // The list builds its native layout with the span it has when it is attached, and Android can miss a span change made
        // while the list is laying out (the cards then stay in two wide columns). So the span is right from the start, worked
        // out from the screen's width, and OnSizeAllocated normally finds nothing to change.
        DisplayInfo display = DeviceDisplay.Current.MainDisplayInfo;
        _itemsLayout.Span = GetColumnCount(display.Width / display.Density);
    }

    // As many columns as fit at the minimum card width, so a phone shows two and a wider screen shows more.
    protected override void OnSizeAllocated(double width, double height)
    {
        base.OnSizeAllocated(width, height);

        if (width <= 0)
            return;

        int columnCount = GetColumnCount(width);
        if (columnCount == _itemsLayout.Span)
            return;

        // The page is not as wide as the screen (it was rotated, or the window resized): the change is made after this layout
        // pass, not inside it.
        Dispatcher.Dispatch(() => _itemsLayout.Span = columnCount);
    }

    protected override void OnAppearing()
    {
        base.OnAppearing();

        _viewModel.LoadCommand.Execute(null);
        _viewModel.VerifyInstalledCommand.Execute(null);
    }

    // While a filter's popup is open, the back button closes it instead of leaving the page.
    protected override bool OnBackButtonPressed()
    {
        if (!_viewModel.IsChooserOpen)
            return base.OnBackButtonPressed();

        _viewModel.CloseChooserCommand.Execute(null);
        return true;
    }

    private static int GetColumnCount(double width) =>
        Math.Max(MinimumColumnCount, (int)(width / MinimumCardWidth));
}
