using AzurLaneModManager.DesktopApp.ViewModels.Import;


namespace AzurLaneModManager.DesktopApp.Pages.Import;

/// <summary>
/// The review of an import, opened from the import's start once the chosen directory or file has been read.
/// </summary>
public partial class ImportReviewPage : ContentPage
{
    private readonly ImportReviewViewModel _viewModel;

    public ImportReviewPage(ImportReviewViewModel viewModel)
    {
        _viewModel = viewModel;

        InitializeComponent();
        BindingContext = _viewModel;
    }

    // A ship chosen with the keyboard takes its button away, and Windows would move the focus on to the next control; it goes back to the search, for the next ship.
    private void OnShipChoiceClicked(object? sender, EventArgs eventArgs) =>
        ShipSearchEntry.Focus();

    // A ship is about to be chosen, so the ships are read again when the mod server has another version of them.
    private void OnShipSearchFocused(object? sender, FocusEventArgs eventArgs) =>
        _viewModel.CheckShipListCommand.Execute(null);

    /// <summary>
    /// Has the small pictures created as large as the details show them, in the screen's own pixels, so they stay sharp.
    /// </summary>
    protected override void OnAppearing()
    {
        base.OnAppearing();

        double pictureSize = (double)Resources["DetailsPictureSize"];
        uint pixelSize = (uint)Math.Ceiling(pictureSize * DeviceDisplay.Current.MainDisplayInfo.Density);
        _viewModel.CreateThumbnailsCommand.Execute(pixelSize);
    }
}
