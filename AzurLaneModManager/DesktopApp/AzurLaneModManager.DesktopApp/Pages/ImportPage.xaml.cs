using AzurLaneModManager.DesktopApp.ViewModels;
using AzurLaneModManager.DisplayedTexts;
using AzurLaneModManager.Mvvm;
using Windows.ApplicationModel.DataTransfer;
using Windows.Storage;
// MAUI and Windows both have these names: the operation is MAUI's, the drop's data is Windows'.
using DataPackageOperation = Microsoft.Maui.Controls.DataPackageOperation;
using DataPackageView = Windows.ApplicationModel.DataTransfer.DataPackageView;

namespace AzurLaneModManager.DesktopApp.Pages;

/// <summary>
/// The import's start: drop a directory or a file on the page, or choose one, to see which mods it holds.
/// </summary>
public partial class ImportPage : ContentPage
{
    private readonly ImportViewModel _viewModel;
    private readonly IErrorReporter _errorReporter;

    public ImportPage(ImportViewModel viewModel, IErrorReporter errorReporter)
    {
        _viewModel = viewModel;
        _errorReporter = errorReporter;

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

    // Only files and directories from the Explorer can be dropped; the Windows drag tells what it holds. The drop is a
    // copy, so the Explorer leaves the source alone, but the pointer says it imports instead of "Copy".
    private void OnDragOver(object? sender, DragEventArgs eventArgs)
    {
        Microsoft.UI.Xaml.DragEventArgs? platformArgs = eventArgs.PlatformArgs?.DragEventArgs;
        if (platformArgs is null || !platformArgs.DataView.Contains(StandardDataFormats.StorageItems))
        {
            eventArgs.AcceptedOperation = DataPackageOperation.None;
            return;
        }

        eventArgs.AcceptedOperation = DataPackageOperation.Copy;
        platformArgs.DragUIOverride.Caption = DisplayableText.Import.DropCaption;
        platformArgs.DragUIOverride.IsGlyphVisible = false;
    }

    // The first of what was dropped is imported. Its path is read after the drop, so the drop waits for that, and not for
    // the import.
    private void OnDrop(object? sender, DropEventArgs eventArgs)
    {
        Microsoft.UI.Xaml.DragEventArgs? platformArgs = eventArgs.PlatformArgs?.DragEventArgs;
        if (platformArgs is null || !platformArgs.DataView.Contains(StandardDataFormats.StorageItems))
            return;

        eventArgs.Handled = true;
        DataPackageView dataView = platformArgs.DataView;
        Microsoft.UI.Xaml.DragOperationDeferral deferral = platformArgs.GetDeferral();
        Task.Run(ImportDroppedAsync);

        async Task ImportDroppedAsync()
        {
            try
            {
                string? path = await ReadFirstPathAsync();
                if (path is not null)
                    await MainThread.InvokeOnMainThreadAsync(() => _viewModel.ImportAsync(path));
            }
            catch (Exception exception)
            {
                _errorReporter.Report(exception, "Importing what was dropped");
            }
        }

        // The drop's data and its deferral belong to the window's thread: the Explorer waits until the deferral is
        // completed there.
        async Task<string?> ReadFirstPathAsync()
        {
            try
            {
                IReadOnlyList<IStorageItem> items = await MainThread.InvokeOnMainThreadAsync(() => dataView.GetStorageItemsAsync().AsTask());
                // Some things in the Explorer (the recycle bin, a library) are not a place on the disk and have no path.
                string? path = items.Count > 0 ? items[0].Path : null;
                return string.IsNullOrEmpty(path) ? null : path;
            }
            finally
            {
                await MainThread.InvokeOnMainThreadAsync(deferral.Complete);
            }
        }
    }
}
