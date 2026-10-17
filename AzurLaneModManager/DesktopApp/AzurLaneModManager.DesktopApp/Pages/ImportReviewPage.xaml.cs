using AzurLaneModManager.DesktopApp.ViewModels;

namespace AzurLaneModManager.DesktopApp.Pages;

/// <summary>
/// The review of an import, opened from the import's start once the chosen directory or file has been read.
/// </summary>
public partial class ImportReviewPage : ContentPage
{
    public ImportReviewPage(ImportReviewViewModel viewModel)
    {
        InitializeComponent();

        BindingContext = viewModel;
    }
}
