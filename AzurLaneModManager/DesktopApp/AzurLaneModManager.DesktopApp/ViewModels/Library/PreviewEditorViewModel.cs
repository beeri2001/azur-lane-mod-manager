using System.Windows.Input;
using AzurLaneModManager.ApiSearch.Discovery;
using AzurLaneModManager.DesktopApp.ApiIntegration.Discovery;
using AzurLaneModManager.DesktopApp.Gestures;
using AzurLaneModManager.DesktopApp.ModEditing;
using AzurLaneModManager.DesktopApp.ModEditing.Results;
using AzurLaneModManager.DesktopApp.Views;
using AzurLaneModManager.DisplayedTexts;
using AzurLaneModManager.Mods;
using AzurLaneModManager.Mods.Previews;
using AzurLaneModManager.Mvvm;
using AzurLaneModManager.Ui.Services;

namespace AzurLaneModManager.DesktopApp.ViewModels.Library;

/// <summary>
/// The preview editor: where one mod's preview sits on its card (a centre point and a zoom, by dragging and the wheel or the slider) and on its details page (a
///  zoom), opened from the mod's details page (<see cref="Show"/>).
/// The card's square always stays filled, so the centre is kept where the image can be placed.
/// Save edits the mod on the mod server with the new placement and a new card image (<see cref="ModEditService.SavePlacementAsync"/>), and goes back to the mod;
///  leaving with a placement not saved asks first (<see cref="ConfirmLeaveAsync"/>).
/// </summary>
public sealed class PreviewEditorViewModel : ViewModelBase
{
    // How much one notch of the mouse wheel zooms the card.
    private const double ZoomPerWheelNotch = 0.1;

    private const int ZoomDecimals = 2;

    private static readonly IReadOnlyDictionary<ModEditOutcome, string> SaveFailureTexts = new Dictionary<ModEditOutcome, string>
    {
        [ModEditOutcome.Refused] = DisplayableText.PreviewEditor.SaveRefused,
        [ModEditOutcome.ModGone] = DisplayableText.PreviewEditor.SaveModGone,
        [ModEditOutcome.Failed] = DisplayableText.PreviewEditor.SaveFailed,
        [ModEditOutcome.FileUnreadable] = DisplayableText.PreviewEditor.SaveFailed,
        [ModEditOutcome.CopyLeft] = DisplayableText.PreviewEditor.SaveFailed
    };

    private readonly INavigationService _navigationService;
    private readonly IDialogService _dialogService;
    private readonly DesktopApiDiscovery _discovery;
    private readonly ModEditService _modEditService;
    private readonly RelayCommand _resetCommand;
    private readonly AsyncRelayCommand _saveCommand;
    private readonly AsyncRelayCommand _backCommand;
    private Mod? _mod;
    private byte[] _previewFile = [];
    private double _widthPerHeight = 1;
    // The placement being edited; the mod's own is the saved one.
    private ModPreviewPlacement _placement = new ModPreviewPlacement();
    private ImageSource? _preview;
    private bool _isCardTab = true;
    private bool _isSaving;
    private string? _saveFailure;

    public string ModName => _mod?.Name ?? string.Empty;

    /// <summary>
    /// The mod's whole preview image.
    /// </summary>
    public ImageSource? Preview
    {
        get => _preview;
        private set => SetProperty(ref _preview, value);
    }

    /// <summary>
    /// The shape of the preview, its width per height.
    /// </summary>
    public double PreviewWidthPerHeight => _widthPerHeight;

    /// <summary>
    /// The part of the preview the card shows with the placement being edited.
    /// </summary>
    public ModPreviewCrop CardCrop => _placement.FindCardCrop(_widthPerHeight);

    public double DetailsZoom => _placement.DetailsZoom;

    public bool IsCardTab => _isCardTab;

    public bool IsDetailsTab => !_isCardTab;

    /// <summary>
    /// The zoom of the tab that shows: the card's or the details page's.
    /// </summary>
    public double Zoom => _isCardTab ? _placement.CardZoom : _placement.DetailsZoom;

    /// <summary>
    /// Where the slider stands: 0 at the tab's lowest zoom (<see cref="MinimumZoom"/>), 1 at <see cref="ModPreviewPlacement.MaximumZoom"/>.
    /// The slider's own limits never change, so it never pulls its value into new limits and sets that back on the other tab.
    /// A saved zoom below the tab's lowest one (a hand-edited file, or one just under the rounded-up minimum) stands at 0, so opening the editor changes nothing.
    /// </summary>
    public double ZoomPosition
    {
        get => Math.Clamp((Zoom - MinimumZoom) / (ModPreviewPlacement.MaximumZoom - MinimumZoom), 0, 1);
        set => SetZoom(MinimumZoom + (value * (ModPreviewPlacement.MaximumZoom - MinimumZoom)));
    }

    /// <summary>
    /// The lowest zoom of the tab that shows: where the whole image fits the card, or the upright details page.
    /// Rounded up to the zoom's steps, so a zoom rounded to them never falls below it.
    /// </summary>
    public double MinimumZoom =>
        Math.Round(
            Math.Max(ModPreviewPlacement.MinimumZoom, ModPreviewCrop.Factory.FindFittingZoom(_widthPerHeight, _isCardTab ? 1 : 1 / PreviewEditorShapes.PortraitPhoneHeightPerWidth)),
            ZoomDecimals,
            MidpointRounding.ToPositiveInfinity);

    public string ZoomText => DisplayableText.PreviewEditor.ZoomValue(Zoom);

    /// <summary>
    /// Under the zoom: why the last save did not get through, or else how the tab that shows is used.
    /// </summary>
    public string StatusText => _saveFailure ?? (_isCardTab ? DisplayableText.PreviewEditor.CardHint : DisplayableText.PreviewEditor.DetailsHint);

    public string SaveText => _isSaving ? DisplayableText.PreviewEditor.Saving : DisplayableText.PreviewEditor.Save;

    /// <summary>
    /// Why the last save did not get through, or null.
    /// </summary>
    public string? SaveFailure
    {
        get => _saveFailure;
        private set
        {
            if (!SetProperty(ref _saveFailure, value))
                return;

            OnPropertyChanged(nameof(HasSaveFailure));
            OnPropertyChanged(nameof(StatusText));
        }
    }

    public bool HasSaveFailure => _saveFailure is not null;

    /// <summary>
    /// Whether the placement differs from the mod's saved one.
    /// </summary>
    public bool HasChanges => _mod is not null && !IsSamePlacement(_placement, _mod.PreviewPlacement);

    public ICommand ShowCardCommand { get; }

    public ICommand ShowDetailsCommand { get; }

    public ICommand MoveCardCommand { get; }

    public ICommand WheelZoomCommand { get; }

    public ICommand ResetCommand => _resetCommand;

    public ICommand SaveCommand => _saveCommand;

    public ICommand BackCommand => _backCommand;

    /// <summary>
    /// See <see cref="Navigation.ILeaveConfirmation.UnsavedChanges"/>.
    /// </summary>
    public string? UnsavedChanges => HasChanges ? DisplayableText.PreviewEditor.LeaveMessage : null;

    public PreviewEditorViewModel(
        INavigationService navigationService,
        IDialogService dialogService,
        DesktopApiDiscovery discovery,
        ModEditService modEditService,
        IErrorReporter errorReporter,
        ICommandFailureHandler commandFailureHandler)
        : base(errorReporter, commandFailureHandler)
    {
        _navigationService = navigationService;
        _dialogService = dialogService;
        _discovery = discovery;
        _modEditService = modEditService;

        ShowCardCommand = CreateCommand(DisplayableText.Actions.PreviewEditor.ShowCardPosition, () => ShowTab(true));
        ShowDetailsCommand = CreateCommand(DisplayableText.Actions.PreviewEditor.ShowDetailsZoom, () => ShowTab(false));
        MoveCardCommand = CreateCommand<PointerDrag>(DisplayableText.Actions.PreviewEditor.MoveCardPart, MoveCard);
        WheelZoomCommand = CreateCommand<double>(DisplayableText.Actions.PreviewEditor.ZoomWithMouseWheel, notches => SetZoom(Zoom + (notches * ZoomPerWheelNotch)));
        _resetCommand = CreateCommand(DisplayableText.Actions.PreviewEditor.ResetPosition, Reset, () => !_isSaving);
        _saveCommand = CreateAsyncCommand(DisplayableText.Actions.PreviewEditor.SavePosition, SaveAsync, () => HasChanges && !_isSaving);
        _backCommand = CreateAsyncCommand(DisplayableText.Actions.PreviewEditor.Leave, GoBackAsync, () => !_isSaving);
    }

    /// <summary>
    /// Fill the editor with <paramref name="mod"/> and its preview image file <paramref name="previewFile"/>, whose shape is <paramref name="widthPerHeight"/>, before
    ///  it is shown; it starts at the mod's saved placement, on the card.
    /// </summary>
    public void Show(Mod mod, byte[] previewFile, double widthPerHeight)
    {
        _mod = mod;
        _previewFile = previewFile;
        _widthPerHeight = widthPerHeight > 0 ? widthPerHeight : 1;
        _isCardTab = true;
        SaveFailure = null;
        Preview = ImageSource.FromStream(() => new MemoryStream(previewFile));
        OnPropertyChanged(nameof(ModName));
        OnPropertyChanged(nameof(PreviewWidthPerHeight));
        ShowPlacement(mod.PreviewPlacement.Copy());
        OnTabChanged();
    }

    /// <summary>
    /// Whether the editor may be left: true without a new placement, or when the user chooses to discard it.
    /// Not while a save runs.
    /// </summary>
    public async Task<bool> ConfirmLeaveAsync()
    {
        if (_isSaving)
            return false;

        if (!HasChanges)
            return true;

        return await _dialogService.ConfirmAsync(
            DisplayableText.PreviewEditor.LeaveTitle,
            DisplayableText.PreviewEditor.LeaveMessage,
            DisplayableText.PreviewEditor.LeaveDiscard,
            DisplayableText.PreviewEditor.LeaveKeepEditing);
    }

    private void ShowTab(bool isCardTab)
    {
        _isCardTab = isCardTab;
        OnTabChanged();
    }

    private void OnTabChanged()
    {
        OnPropertyChanged(nameof(IsCardTab));
        OnPropertyChanged(nameof(IsDetailsTab));
        OnPropertyChanged(nameof(Zoom));
        OnPropertyChanged(nameof(ZoomPosition));
        OnPropertyChanged(nameof(ZoomText));
        OnPropertyChanged(nameof(StatusText));
    }

    // A drag moves the image with the pointer: the card's part moves the other way, by the share of it the pointer crossed.
    // The centre is kept where the part fits in the image, so dragging back undoes a drag at the edge at once; a part larger than the image stays centred.
    private void MoveCard(PointerDrag drag)
    {
        if (_isSaving)
            return;

        ModPreviewCrop crop = CardCrop;
        ModPreviewPlacement placement = _placement.Copy();
        placement.CardCenterX = crop.CenterX - (drag.DeltaX * crop.Width);
        placement.CardCenterY = crop.CenterY - (drag.DeltaY * crop.Height);
        ModPreviewCrop movedCrop = placement.FindCardCrop(_widthPerHeight);
        placement.CardCenterX = movedCrop.CenterX;
        placement.CardCenterY = movedCrop.CenterY;
        ShowPlacement(placement);
    }

    private void SetZoom(double zoom)
    {
        if (_isSaving || _mod is null)
            return;

        // To the hundredth: finer is not seen, and the wheel's steps add up without odd remainders.
        double clampedZoom = Math.Round(Math.Clamp(zoom, MinimumZoom, ModPreviewPlacement.MaximumZoom), ZoomDecimals);
        ModPreviewPlacement placement = _placement.Copy();
        if (_isCardTab)
        {
            // Around the centre the card shows; the centre is then kept where the zoomed part fits, so zooming in again does not jump.
            ModPreviewCrop shownCrop = CardCrop;
            placement.CardCenterX = shownCrop.CenterX;
            placement.CardCenterY = shownCrop.CenterY;
            placement.CardZoom = clampedZoom;
            ModPreviewCrop zoomedCrop = placement.FindCardCrop(_widthPerHeight);
            placement.CardCenterX = zoomedCrop.CenterX;
            placement.CardCenterY = zoomedCrop.CenterY;
        }
        else
        {
            placement.DetailsZoom = clampedZoom;
        }

        ShowPlacement(placement);
    }

    // Back to the mod's saved placement, on the tab that shows.
    private void Reset()
    {
        if (_isSaving || _mod is null)
            return;

        ModPreviewPlacement placement = _placement.Copy();
        ModPreviewPlacement start = _mod.PreviewPlacement;
        if (_isCardTab)
        {
            placement.CardCenterX = start.CardCenterX;
            placement.CardCenterY = start.CardCenterY;
            placement.CardZoom = start.CardZoom;
        }
        else
        {
            placement.DetailsZoom = start.DetailsZoom;
        }

        ShowPlacement(placement);
    }

    private void ShowPlacement(ModPreviewPlacement placement)
    {
        _placement = placement;
        OnPropertyChanged(nameof(CardCrop));
        OnPropertyChanged(nameof(DetailsZoom));
        OnPropertyChanged(nameof(Zoom));
        OnPropertyChanged(nameof(ZoomPosition));
        OnPropertyChanged(nameof(ZoomText));
        OnPropertyChanged(nameof(HasChanges));
        _saveCommand.RaiseCanExecuteChanged();
    }

    private async Task SaveAsync()
    {
        Mod? mod = _mod;
        if (mod is null || !HasChanges || _isSaving)
            return;

        DiscoveredApi? api = _discovery.Api;
        if (api is null)
        {
            SaveFailure = DisplayableText.PreviewEditor.SaveNotConnected;
            return;
        }

        SetSaving(true);
        SaveFailure = null;
        ModEditResult result;
        try
        {
            result = await _modEditService.SavePlacementAsync(api, mod, _placement, _previewFile);
        }
        finally
        {
            SetSaving(false);
        }

        if (result.EditedMod is null)
        {
            SaveFailure = SaveFailureTexts[result.Outcome];
            return;
        }

        // Saved: the mod has the placement now, so leaving asks nothing.
        _mod = result.EditedMod;
        ShowPlacement(result.EditedMod.PreviewPlacement.Copy());
        await _navigationService.PopAsync();
    }

    private void SetSaving(bool isSaving)
    {
        _isSaving = isSaving;
        OnPropertyChanged(nameof(SaveText));
        _resetCommand.RaiseCanExecuteChanged();
        _saveCommand.RaiseCanExecuteChanged();
        _backCommand.RaiseCanExecuteChanged();
    }

    private async Task GoBackAsync()
    {
        if (await ConfirmLeaveAsync())
            await _navigationService.PopAsync();
    }

    private static bool IsSamePlacement(ModPreviewPlacement first, ModPreviewPlacement second) =>
        first.CardCenterX == second.CardCenterX
            && first.CardCenterY == second.CardCenterY
            && first.CardZoom == second.CardZoom
            && first.DetailsZoom == second.DetailsZoom;
}
