using AzurLaneModManager.MobileApp.Services;
using AzurLaneModManager.MobileApp.ViewModels;

namespace AzurLaneModManager.MobileApp.Pages;

/// <summary>
/// The mod library: lists the mods in the local catalog and narrows them down with the search box and the filters. The
/// number of columns follows the card size the user chose (<see cref="ModCardSizeService"/>) and the page's width.
/// </summary>
public partial class ModListPage : ContentPage
{
    private readonly ModListViewModel _viewModel;
    private readonly ModCardSizeService _modCardSizeService;

    public ModListPage(ModListViewModel viewModel, ModCardSizeService modCardSizeService)
    {
        _viewModel = viewModel;
        _modCardSizeService = modCardSizeService;

        InitializeComponent();
        BindingContext = _viewModel;

        // The list builds its native layout with the span it has when it is attached, and Android can miss a span change made
        // while the list is laying out (the cards then stay in two wide columns). So the span is right from the start, worked
        // out from the screen's width, and OnSizeAllocated normally finds nothing to change.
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
