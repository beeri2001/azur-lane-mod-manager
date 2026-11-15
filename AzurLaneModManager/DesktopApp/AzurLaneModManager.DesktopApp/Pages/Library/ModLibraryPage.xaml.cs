using AzurLaneModManager.DesktopApp.ViewModels.Library;

namespace AzurLaneModManager.DesktopApp.Pages.Library;

/// <summary>
/// The mod library: the mods on the mod server as a grid of cards, with the search and the filters.
/// The grid has as many columns as fit cards of at least <see cref="MinimumCardWidth"/>.
/// The library is read again each time the page shows.
/// The cards' clicks and long presses run the view model's commands (the XAML's gesture recognizers).
/// </summary>
public partial class ModLibraryPage : ContentPage
{
    // As narrow as a card gets: as the phone's library with its medium cards, so the cards have the same shape there (their text area has one height at every width).
    // Three columns in a window of 960, four in the design's 1280.
    private const double MinimumCardWidth = 180;

    private readonly ModLibraryViewModel _viewModel;

    public ModLibraryPage(ModLibraryViewModel viewModel)
    {
        _viewModel = viewModel;

        InitializeComponent();
        BindingContext = _viewModel;
    }

    protected override void OnAppearing()
    {
        base.OnAppearing();

        _viewModel.LoadCommand.Execute(null);
    }

    // As many columns as cards of the minimum width fit, with the spacing between them.
    private void OnCardListSizeChanged(object? sender, EventArgs eventArgs)
    {
        double width = CardList.Width;
        if (width <= 0)
            return;

        double spacing = CardLayout.HorizontalItemSpacing;
        int columnCount = Math.Max(1, (int)((width + spacing) / (MinimumCardWidth + spacing)));
        if (columnCount == CardLayout.Span)
            return;

        // The change is made after the layout pass that is running, not inside it.
        Dispatcher.Dispatch(() => CardLayout.Span = columnCount);
    }
}
