using System.Windows.Input;
using AzurLaneModManager.DesktopApp.ApiIntegration.Clients;
using AzurLaneModManager.DesktopApp.ModEditing.Details;
using AzurLaneModManager.DesktopApp.Services;
using AzurLaneModManager.DesktopApp.Storage;
using AzurLaneModManager.DisplayedTexts;
using AzurLaneModManager.Mods.Edits;
using AzurLaneModManager.Mods.Previews;
using AzurLaneModManager.Mvvm;
using AzurLaneModManager.Ui.Services;

namespace AzurLaneModManager.DesktopApp.ViewModels.Library;

/// <summary>
/// The preview of the mod on the details page, as the edit leaves it: the mod server's image, loaded in the background, or the image on this PC that replaces it.
/// The image can be replaced by one that is chosen, dropped (<see cref="ReplaceAsync"/>) or pasted from the clipboard, and removed; each change raises
///  <see cref="Changed"/>, and the owner checks its details then.
/// The page tells it the details it edits (<see cref="Show"/>) and whether they can be edited (<see cref="ShowPageState"/>).
/// </summary>
public sealed class ModDetailsPreview : ObservableObject
{
    private readonly INavigationService _navigationService;
    private readonly IDialogService _dialogService;
    private readonly ModCatalogClient _modCatalogClient;
    private readonly PathPicker _pathPicker;
    private readonly ImageShapeReader _imageShapeReader;
    private readonly ClipboardImageReader _clipboardImageReader;
    private readonly PastedImageStorage _pastedImageStorage;
    private readonly PreviewEditorViewModel _previewEditorViewModel;
    private readonly IErrorReporter _errorReporter;
    private readonly AsyncRelayCommand _openEditorCommand;
    private readonly AsyncRelayCommand _pasteCommand;
    private EditedModDetails? _details;
    private bool _isEditable;
    private bool _hasChanges;
    // One per load of the mod server's preview, cancelled when the page loads another or a save changes the preview: the download stops, and an image that arrives
    //  afterwards is dropped.
    // A cancelled one is not disposed, since a request that was given its token may still hold it.
    private CancellationTokenSource _catalogPreviewCancellation = new CancellationTokenSource();
    // The mod server's preview of the mod once it is loaded, and the image on this PC that replaces it in the edit.
    private PreviewImage? _catalogPreview;
    private PreviewImage? _newPreview;
    private ImageSource? _image;
    private bool _canPaste;
    // Counts the checks of the clipboard, so an earlier one that ends later is dropped.
    private int _clipboardCheckNumber;

    /// <summary>
    /// The user replaced or removed the preview.
    /// </summary>
    public event EventHandler? Changed;

    /// <summary>
    /// The mod's whole preview image as the edit leaves it (the mod server's, or the one replacing it), or null when it has none or it is still loading.
    /// Not the card's picture: a card shows the crop saved in the preview editor, the details page the whole image with a zoom of its own (<see cref="Zoom"/>).
    /// </summary>
    public ImageSource? Image
    {
        get => _image;
        private set => SetProperty(ref _image, value);
    }

    /// <summary>
    /// The shape of <see cref="Image"/> as its width per height, or null when it is not known.
    /// </summary>
    public double? WidthPerHeight => FindShownImage()?.WidthPerHeight;

    /// <summary>
    /// The zoom <see cref="Image"/> is shown at around its middle (<see cref="ModPreviewPlacement.DetailsZoom"/>): enlarged from 1, shown whole below it.
    /// The mod server's zoom for its preview; none for a preview replacing it, which starts centred.
    /// </summary>
    public double Zoom =>
        _details is not null && _details.PreviewChange == ModPreviewChange.Keep ? _details.Mod.PreviewPlacement.DetailsZoom : ModPreviewPlacement.DefaultZoom;

    /// <summary>
    /// Whether the mod has a preview image as the edit leaves it, also while it is still loading.
    /// </summary>
    public bool HasImage => _details?.HasPreview ?? false;

    /// <summary>
    /// What happens to the preview: the mod server's is kept, a file replaces it, it is removed, or there is none.
    /// </summary>
    public string Text => DescribePreview();

    /// <summary>
    /// Choose the image that replaces the preview, with Windows' picker.
    /// </summary>
    public ICommand ChooseCommand { get; }

    public ICommand RemoveCommand { get; }

    /// <summary>
    /// Make the clipboard's image the preview: a picture that was copied, or an image file copied in the Explorer.
    /// It can run while the clipboard holds one (<see cref="CanPaste"/>).
    /// </summary>
    public ICommand PasteCommand => _pasteCommand;

    /// <summary>
    /// Whether the clipboard holds an image to paste as the preview; it follows the clipboard.
    /// </summary>
    public bool CanPaste
    {
        get => _canPaste;
        private set
        {
            if (SetProperty(ref _canPaste, value))
                _pasteCommand.RaiseCanExecuteChanged();
        }
    }

    /// <summary>
    /// Opens the preview editor for the mod: when its preview has loaded, and the page has no unsaved changes, as the editor saves the mod by itself.
    /// </summary>
    public ICommand OpenEditorCommand => _openEditorCommand;

    /// <summary>
    /// Whether <see cref="OpenEditorCommand"/> can run: the editor works on the mod server's preview as it is, and saves the mod itself.
    /// </summary>
    public bool CanOpenEditor =>
        _details is not null && _isEditable && !_hasChanges && _details.Mod.HasPreviewImage && _catalogPreview is not null && _catalogPreview.WidthPerHeight is not null;

    public ModDetailsPreview(
        INavigationService navigationService,
        IDialogService dialogService,
        ModCatalogClient modCatalogClient,
        PathPicker pathPicker,
        ImageShapeReader imageShapeReader,
        ClipboardImageReader clipboardImageReader,
        PastedImageStorage pastedImageStorage,
        PreviewEditorViewModel previewEditorViewModel,
        IErrorReporter errorReporter,
        ICommandFailureHandler commandFailureHandler)
    {
        _navigationService = navigationService;
        _dialogService = dialogService;
        _modCatalogClient = modCatalogClient;
        _pathPicker = pathPicker;
        _imageShapeReader = imageShapeReader;
        _clipboardImageReader = clipboardImageReader;
        _pastedImageStorage = pastedImageStorage;
        _previewEditorViewModel = previewEditorViewModel;
        _errorReporter = errorReporter;

        _openEditorCommand = new AsyncRelayCommand(_ => OpenEditorAsync(), _ => CanOpenEditor, errorReporter, commandFailureHandler, DisplayableText.Actions.ModDetails.OpenPreviewEditor);
        _pasteCommand = new AsyncRelayCommand(_ => PasteAsync(), _ => _canPaste, errorReporter, commandFailureHandler, DisplayableText.Actions.ModDetails.PastePreview);
        ChooseCommand = new AsyncRelayCommand(_ => ChooseAsync(), null, errorReporter, commandFailureHandler, DisplayableText.Actions.ModDetails.ChoosePreview);
        RemoveCommand = new RelayCommand(_ => Remove(), null, errorReporter, DisplayableText.Actions.ModDetails.RemovePreview);

        // The preview lives as long as the app, as the details page does, so the subscription is never removed.
        clipboardImageReader.ContentChanged += OnClipboardChanged;
    }

    /// <summary>
    /// Show the preview as <paramref name="details"/> leave it, without an image replacing the mod server's.
    /// A pasted image that replaced it in the details shown until now is deleted.
    /// </summary>
    public void Show(EditedModDetails details)
    {
        DeletePastedPreview(_details);
        _details = details;
        _newPreview = null;
        ShowPreview();
    }

    /// <summary>
    /// Load the mod server's preview from <paramref name="previewUri"/>, or none when it is null; the image follows once it is loaded.
    /// Whether the clipboard holds an image is checked again.
    /// </summary>
    public void Load(Uri? previewUri)
    {
        LoadCatalogPreview(previewUri);
        CheckClipboard();
    }

    /// <summary>
    /// Whether the page's details can be edited now (<paramref name="isEditable"/>), and whether they have unsaved changes, which keep the preview editor closed.
    /// </summary>
    public void ShowPageState(bool isEditable, bool hasChanges)
    {
        _isEditable = isEditable;
        _hasChanges = hasChanges;
        ShowEditorAvailability();
    }

    /// <summary>
    /// <paramref name="details"/> were saved: the mod server has the preview they leave, so it is not loaded again, and a load still under way is dropped.
    /// </summary>
    public void KeepSaved(EditedModDetails details)
    {
        if (details.PreviewChange == ModPreviewChange.Keep)
            return;

        CancelCatalogPreviewLoad();
        _catalogPreview = details.PreviewChange == ModPreviewChange.Replace ? _newPreview : null;
    }

    /// <summary>
    /// The first file in <paramref name="paths"/>, dropped on the preview or chosen, becomes the preview, when it is an image.
    /// </summary>
    public async Task ReplaceAsync(IReadOnlyList<string> paths)
    {
        EditedModDetails? details = _details;
        if (details is null || !_isEditable)
            return;

        string? imagePath = await Task.Run(() => paths.FirstOrDefault(File.Exists));
        if (imagePath is null)
            return;

        byte[] imageFile;
        try
        {
            imageFile = await File.ReadAllBytesAsync(imagePath);
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            await _dialogService.AlertAsync(DisplayableText.ModEditing.PreviewNotUsedTitle, DisplayableText.ModEditing.FilesNotAdded, DisplayableText.Common.Ok);
            return;
        }

        double? widthPerHeight = await _imageShapeReader.ReadWidthPerHeightAsync(imageFile);
        if (widthPerHeight is null)
        {
            await _dialogService.AlertAsync(DisplayableText.ModEditing.PreviewNotUsedTitle, DisplayableText.ModEditing.PreviewNotAnImage, DisplayableText.Common.Ok);
            return;
        }

        if (!ReferenceEquals(_details, details) || !_isEditable)
            return;

        DeletePastedPreview(details);
        details.ReplacePreview(imagePath);
        _newPreview = new PreviewImage(imageFile, widthPerHeight);
        ShowPreview();
        Changed?.Invoke(this, EventArgs.Empty);
    }

    // The image as the edit leaves it, and everything that follows from it.
    private void ShowPreview()
    {
        PreviewImage? image = FindShownImage();
        OnPropertyChanged(nameof(WidthPerHeight));
        OnPropertyChanged(nameof(Zoom));
        Image = image is null ? null : ImageSource.FromStream(() => new MemoryStream(image.File));
        OnPropertyChanged(nameof(HasImage));
        OnPropertyChanged(nameof(Text));
        ShowEditorAvailability();
    }

    // The mod server's image, the one replacing it, or none.
    private PreviewImage? FindShownImage() =>
        _details?.PreviewChange switch
        {
            ModPreviewChange.Replace => _newPreview,
            ModPreviewChange.Remove => null,
            _ => _catalogPreview
        };

    private string DescribePreview()
    {
        if (_details is null)
            return string.Empty;

        if (_details.PreviewChange == ModPreviewChange.Replace)
            return _pastedImageStorage.Contains(_details.PreviewSourcePath!) ? DisplayableText.ModEditing.PreviewPasted : DisplayableText.ModEditing.From(_details.PreviewSourcePath!);

        if (_details.PreviewChange == ModPreviewChange.Remove)
            return DisplayableText.ModEditing.PreviewRemoved;

        return _details.Mod.HasPreviewImage ? DisplayableText.ModEditing.PreviewKept : DisplayableText.ModEditing.PreviewNone;
    }

    private void ShowEditorAvailability()
    {
        OnPropertyChanged(nameof(CanOpenEditor));
        _openEditorCommand.RaiseCanExecuteChanged();
    }

    private async Task OpenEditorAsync()
    {
        EditedModDetails? details = _details;
        PreviewImage? preview = _catalogPreview;
        if (details is null || preview is null || preview.WidthPerHeight is not double widthPerHeight || !CanOpenEditor)
            return;

        _previewEditorViewModel.Show(details.Mod, preview.File, widthPerHeight);
        await _navigationService.PushAsync<PreviewEditorViewModel>();
    }

    private async Task ChooseAsync()
    {
        string? path = await _pathPicker.ChooseImageAsync();
        if (path is not null)
            await ReplaceAsync(new string[] { path });
    }

    private void Remove()
    {
        if (_details is null || !_isEditable)
            return;

        DeletePastedPreview(_details);
        _details.RemovePreview();
        _newPreview = null;
        ShowPreview();
        Changed?.Invoke(this, EventArgs.Empty);
    }

    // The clipboard's image is handed on as a file, as a chosen one is; a pasted picture's file goes again when it was not used.
    private async Task PasteAsync()
    {
        EditedModDetails? details = _details;
        if (details is null || !_isEditable)
            return;

        string? imagePath;
        try
        {
            imagePath = await _clipboardImageReader.SaveImageAsync();
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            imagePath = null;
        }

        if (imagePath is null)
        {
            await _dialogService.AlertAsync(DisplayableText.ModEditing.PreviewNotUsedTitle, DisplayableText.ModEditing.PreviewNotPasted, DisplayableText.Common.Ok);
            return;
        }

        await ReplaceAsync(new string[] { imagePath });
        if (!ReferenceEquals(_details, details) || details.PreviewSourcePath != imagePath)
            _pastedImageStorage.Delete(imagePath);
    }

    // A pasted preview's file goes once the edit no longer uses it; a chosen file is the user's own and stays.
    private void DeletePastedPreview(EditedModDetails? details)
    {
        if (details?.PreviewSourcePath is string previewPath)
            _pastedImageStorage.Delete(previewPath);
    }

    private void OnClipboardChanged(object? sender, object eventArgs) =>
        CheckClipboard();

    // Whether the clipboard holds an image, checked in the background.
    private void CheckClipboard()
    {
        Task.Run(CheckAsync);

        async Task CheckAsync()
        {
            try
            {
                await MainThread.InvokeOnMainThreadAsync(ShowClipboardAsync);
            }
            catch (Exception exception)
            {
                _errorReporter.Report(exception, "Checking the clipboard for an image");
            }
        }
    }

    // Only the latest check shows: one started earlier can end later (reading copied files takes longer).
    private async Task ShowClipboardAsync()
    {
        int checkNumber = ++_clipboardCheckNumber;
        bool containsImage = await _clipboardImageReader.ContainsImageAsync();
        if (checkNumber == _clipboardCheckNumber)
            CanPaste = containsImage;
    }

    // The mod server's preview, read in the background; until it arrives, the frame stays empty.
    private void LoadCatalogPreview(Uri? previewUri)
    {
        CancelCatalogPreviewLoad();
        CancellationToken cancellationToken = _catalogPreviewCancellation.Token;
        _catalogPreview = null;
        ShowPreview();

        if (previewUri is not null)
            Task.Run(LoadAsync);

        async Task LoadAsync()
        {
            try
            {
                byte[] imageFile = await _modCatalogClient.GetPreviewAsync(previewUri, cancellationToken);
                double? widthPerHeight = await _imageShapeReader.ReadWidthPerHeightAsync(imageFile);
                MainThread.BeginInvokeOnMainThread(() => ShowCatalogPreview(new PreviewImage(imageFile, widthPerHeight), cancellationToken));
            }
            catch (Exception exception) when (exception is HttpRequestException or TaskCanceledException)
            {
                // The mod server is gone or slow, or the page moved on: the page keeps the empty frame, as a card does without its picture.
            }
            catch (Exception exception)
            {
                _errorReporter.Report(exception, "Loading the mod's preview");
            }
        }
    }

    // The image may have been queued just before the load was cancelled, so the token is checked here too.
    private void ShowCatalogPreview(PreviewImage image, CancellationToken cancellationToken)
    {
        if (cancellationToken.IsCancellationRequested)
            return;

        _catalogPreview = image;
        ShowPreview();
    }

    // Stops loading the mod server's preview; the next load gets a new token.
    private void CancelCatalogPreviewLoad()
    {
        _catalogPreviewCancellation.Cancel();
        _catalogPreviewCancellation = new CancellationTokenSource();
    }

    /// <summary>
    /// A preview image file with its shape, as the page shows it.
    /// </summary>
    private sealed class PreviewImage
    {
        public byte[] File { get; }

        public double? WidthPerHeight { get; }

        public PreviewImage(byte[] file, double? widthPerHeight)
        {
            File = file;
            WidthPerHeight = widthPerHeight;
        }
    }
}
