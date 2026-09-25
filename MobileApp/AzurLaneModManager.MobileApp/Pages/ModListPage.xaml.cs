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
    }

    // As many columns as fit at the minimum card width, so a phone shows two and a wider screen shows more.
    protected override void OnSizeAllocated(double width, double height)
    {
        base.OnSizeAllocated(width, height);

        if (width > 0)
            _itemsLayout.Span = Math.Max(MinimumColumnCount, (int)(width / MinimumCardWidth));
    }

    protected override void OnAppearing()
    {
        base.OnAppearing();

        _viewModel.LoadCommand.Execute(null);
    }

    // While a filter's popup is open, the back button closes it instead of leaving the page.
    protected override bool OnBackButtonPressed()
    {
        if (!_viewModel.IsChooserOpen)
            return base.OnBackButtonPressed();

        _viewModel.CloseChooserCommand.Execute(null);
        return true;
    }
}
