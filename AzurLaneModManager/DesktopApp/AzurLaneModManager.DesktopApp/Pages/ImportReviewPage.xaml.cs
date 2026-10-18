using AzurLaneModManager.DesktopApp.ViewModels;

namespace AzurLaneModManager.DesktopApp.Pages;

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

    // The small pictures are made as large as the details show them, in the screen's own pixels, so they stay sharp.
    protected override void OnAppearing()
    {
        base.OnAppearing();

        double pictureSize = (double)Resources["DetailsPictureSize"];
        uint pixelSize = (uint)Math.Ceiling(pictureSize * DeviceDisplay.Current.MainDisplayInfo.Density);
        _viewModel.MakeThumbnailsCommand.Execute(pixelSize);
    }
}
