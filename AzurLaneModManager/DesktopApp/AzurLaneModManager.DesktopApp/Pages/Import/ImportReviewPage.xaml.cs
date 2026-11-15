using AzurLaneModManager.DesktopApp.ViewModels.Import;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Input;
using Windows.System;
// MAUI has a KeyboardAccelerator of its own (for menu items); the key belongs to WinUI's overlay.
using KeyboardAccelerator = Microsoft.UI.Xaml.Input.KeyboardAccelerator;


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

    // A ship or character chosen with the keyboard takes its button away, and Windows would move the focus on to the next control; it goes back to the search, for
    //  the next one.
    private void OnShipOrCharacterChoiceClicked(object? sender, EventArgs eventArgs) =>
        ShipOrCharacterSearchEntry.Focus();

    // Escape closes the large preview: the key belongs to the overlay, and a hidden element's keys do nothing, so it works only while the preview shows.
    // Without a tooltip naming the key, which Windows would show over the image.
    private void OnLargePreviewOverlayHandlerChanged(object? sender, EventArgs eventArgs)
    {
        if (LargePreviewOverlay.Handler?.PlatformView is not UIElement overlay)
            return;

        KeyboardAccelerator escape = new KeyboardAccelerator { Key = VirtualKey.Escape };
        escape.Invoked += OnEscapeInvoked;
        overlay.KeyboardAccelerators.Add(escape);
        overlay.KeyboardAcceleratorPlacementMode = KeyboardAcceleratorPlacementMode.Hidden;
    }

    private void OnEscapeInvoked(KeyboardAccelerator sender, KeyboardAcceleratorInvokedEventArgs eventArgs)
    {
        eventArgs.Handled = true;
        _viewModel.CloseLargePreviewCommand.Execute(null);
    }

    // A ship or character is about to be chosen, so the ships and characters are read again when the mod server has another version of them.
    private void OnShipOrCharacterSearchFocused(object? sender, FocusEventArgs eventArgs) =>
        _viewModel.CheckShipAndCharacterListsCommand.Execute(null);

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
