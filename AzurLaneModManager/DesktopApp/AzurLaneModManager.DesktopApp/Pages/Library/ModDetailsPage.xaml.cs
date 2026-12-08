using System.ComponentModel;
using AzurLaneModManager.DesktopApp.Navigation;
using AzurLaneModManager.DesktopApp.Services;
using AzurLaneModManager.DesktopApp.ViewModels.Library;
using AzurLaneModManager.DisplayedTexts;
using AzurLaneModManager.Ui.Theme;
using Microsoft.Maui.Platform;

namespace AzurLaneModManager.DesktopApp.Pages.Library;

/// <summary>
/// A mod's details, opened from the library: the preview with the name on the left, what the catalog knows (to edit), the game files and the preview on the right.
/// Files dropped from the Explorer on the area below the files are added (replacing a game file with the same game path), and on the preview (the image on the
///  left, or its card) replace the preview.
/// Left with unsaved changes, it asks first: by its back button, and when the sidebar's library is chosen again (<see cref="ILeaveConfirmation"/>).
/// </summary>
public partial class ModDetailsPage : ContentPage, ILeaveConfirmation
{
    // The share of the page's width the image may use: from the left edge, where the sidebar is, to where the phone's band ends held sideways, a little under the fields.
    private const double BandWidthShare = 0.66;

    // The share of the page's width the fields take, as in the design; never less than their smallest width (MinimumWidthRequest in the XAML).
    private const double FieldsWidthShare = 0.45;

    private readonly ModDetailsViewModel _viewModel;
    private readonly DroppedPathReader _droppedPathReader;

    public ModDetailsPage(ModDetailsViewModel viewModel, DroppedPathReader droppedPathReader)
    {
        _viewModel = viewModel;
        _droppedPathReader = droppedPathReader;

        InitializeComponent();
        BindingContext = _viewModel;

        // The page and its view model live as long as the app, so the subscription is never removed.
        _viewModel.Preview.PropertyChanged += OnPreviewPropertyChanged;
    }

    public string? UnsavedChanges => _viewModel.UnsavedChanges;

    public Task<bool> ConfirmLeaveAsync() =>
        _viewModel.ConfirmLeaveAsync();

    private void OnRootGridSizeChanged(object? sender, EventArgs eventArgs) =>
        ShowBandForSize();

    // While the files are edited, Windows moves the focus on its own (away from a removed row, or back when a picker closes) to the first control that can have it.
    // That was the name: the page jumped up to it, and what was typed next changed the name.
    // The scroll view can have the focus itself, without showing it, so the focus goes there.
    private void OnFieldsScrollViewHandlerChanged(object? sender, EventArgs eventArgs)
    {
        if (FieldsScrollView.Handler?.PlatformView is not Microsoft.UI.Xaml.Controls.ScrollViewer scrollViewer)
            return;

        scrollViewer.IsTabStop = true;
        scrollViewer.UseSystemFocusVisuals = false;
    }

    // A ship or character chosen with the keyboard takes its button away, and Windows would move the focus on to the next control (the description); it goes back
    //  to the search, for the next one.
    private void OnShipOrCharacterChoiceClicked(object? sender, EventArgs eventArgs) =>
        ShipOrCharacterSearchEntry.Focus();

    // A ship or character is about to be chosen, so the ships and characters are read again when the mod server has another version of them.
    private void OnShipOrCharacterSearchFocused(object? sender, FocusEventArgs eventArgs) =>
        _viewModel.CheckShipAndCharacterListsCommand.Execute(null);

    // Windows outlines a button that has the focus twice, in two colours; only one of them shows well on the page, so it is the only one: the page's text colour.
    private void OnShipOrCharacterChoiceHandlerChanged(object? sender, EventArgs eventArgs)
    {
        if (sender is not Button button || button.Handler?.PlatformView is not Microsoft.UI.Xaml.Controls.Button nativeButton)
            return;

        Color focusColor = Application.Current?.RequestedTheme == AppTheme.Light ? AppColors.DetailsTextLight : AppColors.DetailsText;
        nativeButton.FocusVisualPrimaryBrush = new Microsoft.UI.Xaml.Media.SolidColorBrush(focusColor.ToWindowsColor());
        nativeButton.FocusVisualSecondaryBrush = new Microsoft.UI.Xaml.Media.SolidColorBrush(Microsoft.UI.Colors.Transparent);
    }

    private void OnNewFilesDragOver(object? sender, DragEventArgs eventArgs) =>
        _droppedPathReader.AcceptDrag(eventArgs, DisplayableText.ModEditing.DropAddCaption);

    private void OnNewFilesDrop(object? sender, DropEventArgs eventArgs) =>
        _droppedPathReader.ReadDrop(eventArgs, _viewModel.AddFilesAsync, "Adding what was dropped to a mod");

    private void OnUnusedFilesDrop(object? sender, DropEventArgs eventArgs) =>
        _droppedPathReader.ReadDrop(eventArgs, _viewModel.AddUnusedFilesAsync, "Keeping what was dropped with a mod as unused files");

    private void OnPreviewDragOver(object? sender, DragEventArgs eventArgs) =>
        _droppedPathReader.AcceptDrag(eventArgs, DisplayableText.ModEditing.DropPreviewCaption);

    private void OnPreviewDrop(object? sender, DropEventArgs eventArgs) =>
        _droppedPathReader.ReadDrop(eventArgs, _viewModel.Preview.ReplaceAsync, "Using what was dropped as a mod's preview");

    private void OnPreviewPropertyChanged(object? sender, PropertyChangedEventArgs eventArgs)
    {
        if (eventArgs.PropertyName == nameof(ModDetailsPreview.WidthPerHeight))
            ShowBandForSize();
    }

    // As the phone's details held sideways: the image is always as tall as the page.
    // An upright image is shown whole, in a frame as wide as its shape makes it at that height, at the band's left edge.
    // An image too wide for the band fills the band and loses its sides.
    // A mod without a preview fills the band with its placeholder colour.
    // The fields take their share of the width, at least their smallest width.
    private void ShowBandForSize()
    {
        double width = RootGrid.Width;
        double height = RootGrid.Height;
        if (width <= 0 || height <= 0)
            return;

        double bandWidth = width * BandWidthShare;
        double? widthPerHeight = _viewModel.Preview.WidthPerHeight;
        double frameWidth = widthPerHeight is double shape ? Math.Min(height * shape, bandWidth) : bandWidth;

        PreviewBand.WidthRequest = bandWidth;
        PreviewFrame.WidthRequest = frameWidth;
        FieldsScrollView.WidthRequest = Math.Max(width * FieldsWidthShare, FieldsScrollView.MinimumWidthRequest);
    }
}
