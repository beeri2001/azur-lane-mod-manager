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

    protected override async void OnAppearing()
    {
        base.OnAppearing();

        try
        {
            await _viewModel.LoadAsync();
        }
        catch (Exception exception)
        {
            System.Diagnostics.Debug.WriteLine($"[{nameof(ModListPage)}] Loading the mod list failed: {exception}");
        }
    }

    // While a filter's popup is open, the back button closes it instead of leaving the page.
    protected override bool OnBackButtonPressed()
    {
        if (!_viewModel.IsChooserOpen)
            return base.OnBackButtonPressed();

        _viewModel.CloseChooser();
        return true;
    }

    private void OnStateFilterTapped(object? sender, TappedEventArgs eventArgs)
    {
        _viewModel.OpenStateChooser();
    }

    private void OnTypeFilterTapped(object? sender, TappedEventArgs eventArgs)
    {
        _viewModel.OpenTypeChooser();
    }

    private void OnSubTypeFilterTapped(object? sender, TappedEventArgs eventArgs)
    {
        _viewModel.OpenSubTypeChooser();
    }

    private void OnChooserBackdropTapped(object? sender, TappedEventArgs eventArgs)
    {
        _viewModel.CloseChooser();
    }

    private void OnChooserOptionTapped(object? sender, TappedEventArgs eventArgs)
    {
        if (eventArgs.Parameter is FilterChip chip)
            _viewModel.SelectChooserChip(chip);
    }
}
