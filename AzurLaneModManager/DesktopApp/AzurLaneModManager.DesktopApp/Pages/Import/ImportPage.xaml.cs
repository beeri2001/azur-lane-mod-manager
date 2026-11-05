using AzurLaneModManager.DesktopApp.Services;
using AzurLaneModManager.DesktopApp.ViewModels.Import;
using AzurLaneModManager.DisplayedTexts;

namespace AzurLaneModManager.DesktopApp.Pages.Import;

/// <summary>
/// The import's start: drop a directory or a file on the page, or choose one, to see which mods it holds.
/// </summary>
public partial class ImportPage : ContentPage
{
    private readonly ImportViewModel _viewModel;
    private readonly DroppedPathReader _droppedPathReader;

    public ImportPage(ImportViewModel viewModel, DroppedPathReader droppedPathReader)
    {
        _viewModel = viewModel;
        _droppedPathReader = droppedPathReader;

        InitializeComponent();
        BindingContext = _viewModel;
    }

    // A review read while another section showed opens now, and the mods not uploaded and the unfinished uploads are read
    // again.
    protected override void OnAppearing()
    {
        base.OnAppearing();

        _viewModel.OpenWaitingReviewCommand.Execute(null);
        _viewModel.LoadFailedUploadsCommand.Execute(null);
        _viewModel.UnfinishedUploads.LoadCommand.Execute(null);
    }

    private void OnDragOver(object? sender, DragEventArgs eventArgs) =>
        _droppedPathReader.AcceptDrag(eventArgs, DisplayableText.Import.DropCaption);

    // The first of what was dropped is imported.
    private void OnDrop(object? sender, DropEventArgs eventArgs) =>
        _droppedPathReader.ReadDrop(eventArgs, paths => _viewModel.ImportAsync(paths[0]), "Importing what was dropped");
}
