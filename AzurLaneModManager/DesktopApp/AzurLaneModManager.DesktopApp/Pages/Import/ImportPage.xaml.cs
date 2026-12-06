using AzurLaneModManager.DesktopApp.Services;
using AzurLaneModManager.DesktopApp.ViewModels.Import;
using AzurLaneModManager.DisplayedTexts;

namespace AzurLaneModManager.DesktopApp.Pages.Import;

/// <summary>
/// The import's start: drop directories or files on the page, or choose a directory or files, to see which mods they hold.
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

    /// <summary>
    /// Opens a review that was read while another section showed, and reads the mods not uploaded and the unfinished uploads again.
    /// </summary>
    protected override void OnAppearing()
    {
        base.OnAppearing();

        _viewModel.OpenWaitingReviewCommand.Execute(null);
        _viewModel.LoadFailedUploadsCommand.Execute(null);
        _viewModel.LoadWaitingGameFilesCommand.Execute(null);
        _viewModel.UnfinishedUploads.LoadCommand.Execute(null);
    }

    private void OnDragOver(object? sender, DragEventArgs eventArgs) =>
        _droppedPathReader.AcceptDrag(eventArgs, DisplayableText.Import.DropCaption);

    private void OnDrop(object? sender, DropEventArgs eventArgs) =>
        _droppedPathReader.ReadDrop(eventArgs, _viewModel.ImportAsync, "Importing what was dropped");
}
