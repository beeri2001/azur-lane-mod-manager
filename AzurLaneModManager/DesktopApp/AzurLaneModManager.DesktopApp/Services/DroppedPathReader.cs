using AzurLaneModManager.Mvvm;
using Windows.ApplicationModel.DataTransfer;
using Windows.Storage;
// MAUI and Windows both have these names: the operation is MAUI's, the drop's data is Windows'.
using DataPackageOperation = Microsoft.Maui.Controls.DataPackageOperation;
using DataPackageView = Windows.ApplicationModel.DataTransfer.DataPackageView;

namespace AzurLaneModManager.DesktopApp.Services;

/// <summary>
/// Takes files and directories dropped from the Explorer on a page: says whether a drag holds any, and reads the paths
/// of a drop. Anything else (text, an image from a browser) cannot be dropped.
/// </summary>
public sealed class DroppedPathReader
{
    private readonly IErrorReporter _errorReporter;

    public DroppedPathReader(IErrorReporter errorReporter)
    {
        _errorReporter = errorReporter;
    }

    /// <summary>
    /// Accept a drag that holds files or directories from the Explorer, with the pointer saying
    /// <paramref name="caption"/> (the drop is a copy, so the Explorer leaves the source alone, but the pointer does not
    /// say "Copy"); refuse anything else. Either way the drag goes no further, so the window, which refuses every drag no
    /// drop area took (see MauiProgram), does not overrule it.
    /// </summary>
    public void AcceptDrag(DragEventArgs eventArgs, string caption)
    {
        Microsoft.UI.Xaml.DragEventArgs? platformArgs = eventArgs.PlatformArgs?.DragEventArgs;
        if (platformArgs is null)
        {
            eventArgs.AcceptedOperation = DataPackageOperation.None;
            return;
        }

        platformArgs.Handled = true;
        if (!platformArgs.DataView.Contains(StandardDataFormats.StorageItems))
        {
            eventArgs.AcceptedOperation = DataPackageOperation.None;
            return;
        }

        eventArgs.AcceptedOperation = DataPackageOperation.Copy;
        platformArgs.DragUIOverride.Caption = caption;
        platformArgs.DragUIOverride.IsGlyphVisible = false;
    }

    /// <summary>
    /// Read the paths of what was dropped and hand them to <paramref name="useAsync"/>, which runs on the main thread. The
    /// drop waits for the paths, not for <paramref name="useAsync"/>. A failure of it is reported as
    /// <paramref name="operationName"/>.
    /// </summary>
    public void ReadDrop(DropEventArgs eventArgs, Func<IReadOnlyList<string>, Task> useAsync, string operationName)
    {
        Microsoft.UI.Xaml.DragEventArgs? platformArgs = eventArgs.PlatformArgs?.DragEventArgs;
        if (platformArgs is null || !platformArgs.DataView.Contains(StandardDataFormats.StorageItems))
            return;

        eventArgs.Handled = true;
        DataPackageView dataView = platformArgs.DataView;
        Microsoft.UI.Xaml.DragOperationDeferral deferral = platformArgs.GetDeferral();
        Task.Run(UseDroppedAsync);

        async Task UseDroppedAsync()
        {
            try
            {
                IReadOnlyList<string> paths = await ReadPathsAsync();
                if (paths.Count > 0)
                    await MainThread.InvokeOnMainThreadAsync(() => useAsync(paths));
            }
            catch (Exception exception)
            {
                _errorReporter.Report(exception, operationName);
            }
        }

        // The drop's data and its deferral belong to the window's thread: the Explorer waits until the deferral is
        // completed there.
        async Task<IReadOnlyList<string>> ReadPathsAsync()
        {
            try
            {
                IReadOnlyList<IStorageItem> items = await MainThread.InvokeOnMainThreadAsync(() => dataView.GetStorageItemsAsync().AsTask());

                // Some things in the Explorer (the recycle bin, a library) are not a place on the disk and have no path.
                IEnumerable<string> query =
                    from item in items
                    where !string.IsNullOrEmpty(item.Path)
                    select item.Path;

                return query.ToList();
            }
            finally
            {
                await MainThread.InvokeOnMainThreadAsync(deferral.Complete);
            }
        }
    }
}
