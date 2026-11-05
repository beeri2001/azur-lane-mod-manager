using System.Text.Json;
using System.Windows.Input;
using AzurLaneModManager.ApiContract.Discovery;
using AzurLaneModManager.Bundles.Identity;
using AzurLaneModManager.DesktopApp.ApiIntegration.Clients;
using AzurLaneModManager.DesktopApp.ApiIntegration.Discovery;
using AzurLaneModManager.DesktopApp.ModEditing;
using AzurLaneModManager.DesktopApp.ModEditing.Details;
using AzurLaneModManager.DesktopApp.ModEditing.Events;
using AzurLaneModManager.DesktopApp.ModEditing.Results;
using AzurLaneModManager.DesktopApp.Services;
using AzurLaneModManager.DesktopApp.Storage;
using AzurLaneModManager.DesktopApp.ViewModels.Ships;
using AzurLaneModManager.DisplayedTexts;
using AzurLaneModManager.Events;
using AzurLaneModManager.Mods;
using AzurLaneModManager.Mods.Classification;
using AzurLaneModManager.Mods.Drafts;
using AzurLaneModManager.Mods.Edits;
using AzurLaneModManager.Mods.Previews;
using AzurLaneModManager.Mods.Validation;
using AzurLaneModManager.Mvvm;
using AzurLaneModManager.Ships;
using AzurLaneModManager.Ui.Services;
using AzurLaneModManager.Ui.ViewModels;

namespace AzurLaneModManager.DesktopApp.ViewModels.Library;

/// <summary>
/// The details of one mod, editable: everything the catalog knows about it, its game files and its preview. The fields
/// edit the page's own copy of the details (<see cref="EditedModDetails"/>), which is checked as the import review checks
/// a mod (<see cref="ModMetadataValidator"/>, and the names taken on the mod server by other mods and unfinished uploads).
/// Files can be added, each to the game path its bundle names (replacing the mod's file with that path), game files
/// removed, unused files added and removed, and the preview replaced or removed; files and images come from Windows'
/// pickers or are dropped on the page (<see cref="AddFilesAsync"/>, <see cref="AddUnusedFilesAsync"/>,
/// <see cref="ReplacePreviewAsync"/>), and the preview can be pasted from the clipboard
/// (<see cref="PastePreviewCommand"/>). A card says what changed, with Discard, Save as
/// new mod and Save; Save sends the details to the mod server (<see cref="ModEditService"/>), Save as new mod saves
/// them as a copy of the mod, which the page shows then. Leaving with changes asks first
/// (<see cref="ConfirmLeaveAsync"/>). The mod can be deleted, after asking.
/// </summary>
public sealed class ModDetailsViewModel : ViewModelBase
{
    private static readonly IReadOnlyDictionary<ModMetadataProblem, string> ShipProblemTexts = new Dictionary<ModMetadataProblem, string>
    {
        [ModMetadataProblem.ShipMissing] = DisplayableText.ModEditing.ProblemShipMissing,
        [ModMetadataProblem.MoreThanOneShip] = DisplayableText.ModEditing.ProblemMoreThanOneShip
    };

    private static readonly IReadOnlyDictionary<ModFilesProblem, string> FileProblemTexts = new Dictionary<ModFilesProblem, string>
    {
        [ModFilesProblem.FilesMissing] = DisplayableText.ModEditing.ProblemFilesMissing,
        [ModFilesProblem.UnusableFiles] = DisplayableText.ModEditing.ProblemUnusableFiles
    };

    // What an added file's bundle reading makes it, when it cannot be one of the mod's game files.
    private static readonly IReadOnlyDictionary<UnityBundleRead, EditedModFileProblem> UnusableFileProblems = new Dictionary<UnityBundleRead, EditedModFileProblem>
    {
        [UnityBundleRead.NotBundle] = EditedModFileProblem.NotBundle,
        [UnityBundleRead.Damaged] = EditedModFileProblem.Damaged,
        [UnityBundleRead.Unreadable] = EditedModFileProblem.Unreadable
    };

    private static readonly IReadOnlyDictionary<ModDetailsField, string> FieldNames = new Dictionary<ModDetailsField, string>
    {
        [ModDetailsField.Name] = DisplayableText.ModEditing.FieldName,
        [ModDetailsField.Ships] = DisplayableText.ModEditing.FieldShips,
        [ModDetailsField.Category] = DisplayableText.ModEditing.FieldCategory,
        [ModDetailsField.SubCategory] = DisplayableText.ModEditing.FieldSubCategory,
        [ModDetailsField.Description] = DisplayableText.ModEditing.FieldDescription,
        [ModDetailsField.Authors] = DisplayableText.ModEditing.FieldAuthors,
        [ModDetailsField.Source] = DisplayableText.ModEditing.FieldSource,
        [ModDetailsField.Tags] = DisplayableText.ModEditing.FieldTags,
        [ModDetailsField.Files] = DisplayableText.ModEditing.FieldFiles,
        [ModDetailsField.Preview] = DisplayableText.ModEditing.FieldPreview,
        [ModDetailsField.UnusedFiles] = DisplayableText.ModEditing.FieldUnusedFiles
    };

    private static readonly IReadOnlyDictionary<ModEditOutcome, string> SaveFailureTexts = new Dictionary<ModEditOutcome, string>
    {
        [ModEditOutcome.Refused] = DisplayableText.ModEditing.SaveRefused,
        [ModEditOutcome.ModGone] = DisplayableText.ModEditing.SaveModGone,
        [ModEditOutcome.Failed] = DisplayableText.ModEditing.SaveFailed,
        [ModEditOutcome.FileUnreadable] = DisplayableText.ModEditing.SaveFileUnreadable
    };

    private static readonly IReadOnlyDictionary<ModEditOutcome, string> SaveAsNewFailureTexts = new Dictionary<ModEditOutcome, string>
    {
        [ModEditOutcome.Refused] = DisplayableText.ModEditing.SaveAsNewRefused,
        [ModEditOutcome.ModGone] = DisplayableText.ModEditing.SaveModGone,
        [ModEditOutcome.Failed] = DisplayableText.ModEditing.SaveFailed,
        [ModEditOutcome.FileUnreadable] = DisplayableText.ModEditing.SaveFileUnreadable,
        [ModEditOutcome.CopyLeft] = DisplayableText.ModEditing.SaveAsNewCopyLeft
    };

    private static readonly IReadOnlyDictionary<ModDeleteOutcome, string> DeleteFailureTexts = new Dictionary<ModDeleteOutcome, string>
    {
        [ModDeleteOutcome.InUse] = DisplayableText.ModEditing.DeleteInUse,
        [ModDeleteOutcome.Failed] = DisplayableText.ModEditing.DeleteFailed
    };

    private static readonly IReadOnlyDictionary<string, string> CategoryTexts = new Dictionary<string, string>
    {
        [ModConstants.Categories.Skin] = DisplayableText.Import.Skin,
        [ModConstants.Categories.LoadingScreen] = DisplayableText.Import.LoadingScreen,
        [ModConstants.Categories.LoginScreen] = DisplayableText.Import.LoginScreen,
        [ModConstants.Categories.StoryPainting] = DisplayableText.Import.StoryPainting
    };

    private static readonly IReadOnlyDictionary<string, string> SkinSubCategoryTexts = new Dictionary<string, string>
    {
        [ModConstants.SkinSubCategories.Static] = DisplayableText.Import.Static,
        [ModConstants.SkinSubCategories.Dynamic] = DisplayableText.Import.Dynamic,
        [ModConstants.SkinSubCategories.Live2D] = DisplayableText.Import.Live2D
    };

    private readonly INavigationService _navigationService;
    private readonly IDialogService _dialogService;
    private readonly ModCatalogClient _modCatalogClient;
    private readonly ModDraftClient _modDraftClient;
    private readonly DesktopApiDiscovery _discovery;
    private readonly ModMetadataValidator _metadataValidator;
    private readonly ModEditService _modEditService;
    private readonly AddedFileFinder _addedFileFinder;
    private readonly UnityBundleIdentityReader _unityBundleIdentityReader;
    private readonly PathPicker _pathPicker;
    private readonly ImageShapeReader _imageShapeReader;
    private readonly ClipboardImageReader _clipboardImageReader;
    private readonly PastedImageStorage _pastedImageStorage;
    private readonly ModCategoryClassifier _categoryClassifier;
    private readonly SkinShipFinder _skinShipFinder;
    private readonly SkinAnimationClassifier _skinAnimationClassifier;
    private readonly ModSearch _modSearch;
    private readonly ShipService _shipService;
    private readonly ShipNameFormatter _shipNameFormatter;
    private readonly IErrorReporter _errorReporter;
    private readonly PreviewEditorViewModel _previewEditorViewModel;
    private readonly AsyncRelayCommand _openPreviewEditorCommand;
    private readonly AsyncRelayCommand _pastePreviewCommand;
    private readonly AsyncRelayCommand _backCommand;
    private readonly AsyncRelayCommand _saveCommand;
    private readonly AsyncRelayCommand _saveAsNewCommand;
    private readonly RelayCommand _discardCommand;
    private readonly AsyncRelayCommand _deleteCommand;
    private EditedModDetails? _details;
    private ModCard? _card;
    // Counts the mods the page was given, so a preview or the taken names that arrive after the page moved on are dropped,
    // also when the same mod was opened again meanwhile.
    private int _showNumber;
    // Counts the loads of the mod server's preview, so one that arrives after a save changed the preview is dropped.
    private int _catalogPreviewNumber;
    // The mod server's preview of the mod once it is loaded, and the image on this PC that replaces it in the edit.
    private PreviewImage? _catalogPreview;
    private PreviewImage? _newPreview;
    private ImageSource? _preview;
    private double? _previewWidthPerHeight;
    private double _previewZoom = ModPreviewPlacement.MinimumZoom;
    private string _previewText = string.Empty;
    private bool _canPastePreview;
    // Counts the checks of the clipboard, so an earlier one that ends later is dropped.
    private int _clipboardCheckNumber;
    private string _summary = string.Empty;
    private IReadOnlyList<string> _tags = [];
    private string _newTag = string.Empty;
    private HashSet<string> _takenNames = [];
    private string? _takenNamesNote;
    private IReadOnlyList<string> _problems = [];
    private IReadOnlyList<ModDetailsField> _changes = [];
    private bool _isSaving;
    private bool _isDeleting;
    private string? _saveFailure;
    private string _gameFilesTitle = string.Empty;
    private IReadOnlyList<GameFileRow> _gameFiles = [];
    private string _unusedFilesTitle = string.Empty;
    private IReadOnlyList<UnusedFileRow> _unusedFiles = [];

    /// <summary>
    /// The mod's card, for its name and its placeholder colour.
    /// </summary>
    public ModCard? Card
    {
        get => _card;
        private set => SetProperty(ref _card, value);
    }

    /// <summary>
    /// The mod's whole preview image as the edit leaves it (the mod server's, or the one replacing it), or null when it
    /// has none or it is still loading. Not the card's picture: a card shows the crop saved in the preview editor, the
    /// details page the whole image with a zoom of its own (<see cref="PreviewZoom"/>).
    /// </summary>
    public ImageSource? Preview
    {
        get => _preview;
        private set => SetProperty(ref _preview, value);
    }

    /// <summary>
    /// The shape of <see cref="Preview"/> as its width per height, or null when it is not known.
    /// </summary>
    public double? PreviewWidthPerHeight
    {
        get => _previewWidthPerHeight;
        private set => SetProperty(ref _previewWidthPerHeight, value);
    }

    /// <summary>
    /// How much <see cref="Preview"/> is enlarged around its middle (<see cref="ModPreviewPlacement.DetailsZoom"/>): the
    /// mod server's zoom for its preview, none for a preview replacing it, which starts centred.
    /// </summary>
    public double PreviewZoom
    {
        get => _previewZoom;
        private set => SetProperty(ref _previewZoom, value);
    }

    /// <summary>
    /// Whether the mod has a preview image as the edit leaves it, also while it is still loading.
    /// </summary>
    public bool HasPreview => _details?.HasPreview ?? false;

    /// <summary>
    /// What happens to the preview: the mod server's is kept, a file replaces it, it is removed, or there is none.
    /// </summary>
    public string PreviewText
    {
        get => _previewText;
        private set => SetProperty(ref _previewText, value);
    }

    /// <summary>
    /// The line under the name: "Belfast · skin, live2d · 4 files", as the catalog has the mod.
    /// </summary>
    public string Summary
    {
        get => _summary;
        private set => SetProperty(ref _summary, value);
    }

    public string Name
    {
        get => _details?.Name ?? string.Empty;
        set => EditDetails(details => details.Name = value);
    }

    /// <summary>
    /// The mod's ships, as the page's copy has them.
    /// </summary>
    public ShipPicker Ships { get; }

    public string Description
    {
        get => _details?.Description ?? string.Empty;
        set => EditDetails(details => details.Description = value);
    }

    /// <summary>
    /// The authors in one line, separated by commas.
    /// </summary>
    public string Authors
    {
        get => _details is null ? string.Empty : string.Join(", ", _details.Authors);
        set => EditDetails(details => details.Authors = SplitAuthors(value));
    }

    public string Source
    {
        get => _details?.Source ?? string.Empty;
        set => EditDetails(details => details.Source = value);
    }

    /// <summary>
    /// The mod's type, "Skin": it follows from the mod's files and is not chosen.
    /// </summary>
    public string CategoryText =>
        _details is null ? string.Empty : CategoryTexts.GetValueOrDefault(_details.Category, _details.Category);

    /// <summary>
    /// How a skin or a story painting is animated, "Live2D", as its files show; only for those (<see cref="IsAnimated"/>).
    /// </summary>
    public string SubCategoryText =>
        _details?.SubCategory is string subCategory ? SkinSubCategoryTexts.GetValueOrDefault(subCategory, subCategory) : string.Empty;

    /// <summary>
    /// Whether the mod is a skin or a story painting, which are animated (<see cref="ModConstants.AnimatedCategories"/>).
    /// </summary>
    public bool IsAnimated => _details is not null && ModConstants.AnimatedCategories.Contains(_details.Category);

    public IReadOnlyList<string> Tags
    {
        get => _tags;
        private set => SetProperty(ref _tags, value);
    }

    /// <summary>
    /// The tag being typed, added with <see cref="AddTagCommand"/>.
    /// </summary>
    public string NewTag
    {
        get => _newTag;
        set => SetProperty(ref _newTag, value);
    }

    /// <summary>
    /// Why the names taken on the mod server are not checked (not connected, or they could not be read); null when they
    /// are.
    /// </summary>
    public string? TakenNamesNote
    {
        get => _takenNamesNote;
        private set
        {
            if (SetProperty(ref _takenNamesNote, value))
                OnPropertyChanged(nameof(HasTakenNamesNote));
        }
    }

    public bool HasTakenNamesNote => _takenNamesNote is not null;

    /// <summary>
    /// What keeps the details from being saved, in a sentence each.
    /// </summary>
    public IReadOnlyList<string> Problems
    {
        get => _problems;
        private set
        {
            if (SetProperty(ref _problems, value))
                OnPropertyChanged(nameof(HasProblems));
        }
    }

    public bool HasProblems => _problems.Count > 0;

    /// <summary>
    /// Whether the details differ from the catalog's: the card with Discard and Save shows.
    /// </summary>
    public bool HasChanges => _changes.Count > 0;

    /// <summary>
    /// "Unsaved changes: description, tags", or why the last save did not get through.
    /// </summary>
    public string ChangesText => _saveFailure ?? DisplayableText.ModEditing.Changes(DescribeChanges());

    /// <summary>
    /// Whether the last save did not get through; the card then says why.
    /// </summary>
    public bool HasSaveFailure => _saveFailure is not null;

    public bool IsSaving
    {
        get => _isSaving;
        private set
        {
            if (!SetProperty(ref _isSaving, value))
                return;

            OnPropertyChanged(nameof(SaveText));
            OnEditableChanged();
        }
    }

    /// <summary>
    /// Whether the fields can be changed, discarded or left, and the mod deleted: not while a save runs, which sends the
    /// details they had when Save was clicked, nor while the mod is being deleted.
    /// </summary>
    public bool IsEditable => !_isSaving && !_isDeleting;

    public string SaveText => _isSaving ? DisplayableText.ModEditing.Saving : DisplayableText.ModEditing.Save;

    /// <summary>
    /// Whether Save would save now: there are changes, they are valid, and no save runs.
    /// </summary>
    public bool CanSaveChanges => CanSave();

    /// <summary>
    /// Whether Save as new mod would save now: as <see cref="CanSaveChanges"/>, with a name other than the mod's.
    /// </summary>
    public bool CanSaveAsNewMod => CanSaveAsNew();

    /// <summary>
    /// Whether the changes keep the mod's name, so they cannot be saved as a new mod: the card says so.
    /// </summary>
    public bool NeedsNameForNewMod => HasChanges && !HasNewName();

    /// <summary>
    /// "Game files · 4", as the edit leaves them.
    /// </summary>
    public string GameFilesTitle
    {
        get => _gameFilesTitle;
        private set => SetProperty(ref _gameFilesTitle, value);
    }

    /// <summary>
    /// The game files the mod will replace, as the edit leaves them.
    /// </summary>
    public IReadOnlyList<GameFileRow> GameFiles
    {
        get => _gameFiles;
        private set => SetProperty(ref _gameFiles, value);
    }

    /// <summary>
    /// "Additional files · 3": the files kept with the mod that are never installed.
    /// </summary>
    public string UnusedFilesTitle
    {
        get => _unusedFilesTitle;
        private set => SetProperty(ref _unusedFilesTitle, value);
    }

    /// <summary>
    /// The unused files the mod will have, by path.
    /// </summary>
    public IReadOnlyList<UnusedFileRow> UnusedFiles
    {
        get => _unusedFiles;
        private set
        {
            if (SetProperty(ref _unusedFiles, value))
                OnPropertyChanged(nameof(HasUnusedFiles));
        }
    }

    /// <summary>
    /// Whether the mod keeps any unused files: without them their card has only a smaller area to add some.
    /// </summary>
    public bool HasUnusedFiles => _unusedFiles.Count > 0;

    /// <summary>
    /// Back to the library: the design's back button on the preview.
    /// With unsaved changes, it asks first.
    /// </summary>
    public ICommand BackCommand => _backCommand;

    /// <summary>
    /// Save the changed details on the mod server, when they are valid.
    /// </summary>
    public ICommand SaveCommand => _saveCommand;

    /// <summary>
    /// Save the changed details as a new mod, when they are valid and have a name of their own: the mod is copied and
    /// the copy changed, and the page shows the copy. The mod stays as it was.
    /// </summary>
    public ICommand SaveAsNewCommand => _saveAsNewCommand;

    /// <summary>
    /// Undo every change: the details are the catalog's again.
    /// </summary>
    public ICommand DiscardCommand => _discardCommand;

    /// <summary>
    /// Delete the mod from the mod server, after asking, and go back to the library.
    /// </summary>
    public ICommand DeleteCommand => _deleteCommand;

    public ICommand AddTagCommand { get; }

    /// <summary>
    /// Remove the tag it is given.
    /// </summary>
    public ICommand RemoveTagCommand { get; }

    /// <summary>
    /// Choose files or a directory's files to add, with Windows' picker.
    /// </summary>
    public ICommand ChooseNewFilesCommand { get; }

    /// <summary>
    /// Remove the <see cref="GameFileRow"/> it is given from the mod.
    /// </summary>
    public ICommand RemoveFileCommand { get; }

    /// <summary>
    /// Choose files to keep with the mod as unused files, with Windows' picker.
    /// </summary>
    public ICommand ChooseUnusedFilesCommand { get; }

    /// <summary>
    /// Remove the <see cref="UnusedFileRow"/> it is given from the mod.
    /// </summary>
    public ICommand RemoveUnusedFileCommand { get; }

    /// <summary>
    /// Choose the image that replaces the preview, with Windows' picker.
    /// </summary>
    public ICommand ChoosePreviewCommand { get; }

    public ICommand RemovePreviewCommand { get; }

    /// <summary>
    /// Make the clipboard's image the preview: a picture that was copied, or an image file copied in the Explorer. It can
    /// run while the clipboard holds one (<see cref="CanPastePreview"/>).
    /// </summary>
    public ICommand PastePreviewCommand => _pastePreviewCommand;

    /// <summary>
    /// Whether the clipboard holds an image to paste as the preview; it follows the clipboard.
    /// </summary>
    public bool CanPastePreview
    {
        get => _canPastePreview;
        private set
        {
            if (SetProperty(ref _canPastePreview, value))
                _pastePreviewCommand.RaiseCanExecuteChanged();
        }
    }

    /// <summary>
    /// Opens the preview editor for the mod: when its preview has loaded, and the page has no unsaved changes, as the
    /// editor saves the mod by itself.
    /// </summary>
    public ICommand OpenPreviewEditorCommand => _openPreviewEditorCommand;

    public bool CanOpenPreviewEditor => CanOpenEditor();

    public ModDetailsViewModel(
        INavigationService navigationService,
        IDialogService dialogService,
        ModCatalogClient modCatalogClient,
        ModDraftClient modDraftClient,
        DesktopApiDiscovery discovery,
        ModMetadataValidator metadataValidator,
        ModEditService modEditService,
        AddedFileFinder addedFileFinder,
        UnityBundleIdentityReader unityBundleIdentityReader,
        PathPicker pathPicker,
        ImageShapeReader imageShapeReader,
        ClipboardImageReader clipboardImageReader,
        PastedImageStorage pastedImageStorage,
        ModCategoryClassifier categoryClassifier,
        SkinShipFinder skinShipFinder,
        SkinAnimationClassifier skinAnimationClassifier,
        ModSearch modSearch,
        ShipService shipService,
        ModShipChooser shipChooser,
        ShipNameFormatter shipNameFormatter,
        PreviewEditorViewModel previewEditorViewModel,
        IEventBus eventBus,
        IErrorReporter errorReporter,
        ICommandFailureHandler commandFailureHandler)
        : base(errorReporter, commandFailureHandler)
    {
        _navigationService = navigationService;
        _dialogService = dialogService;
        _modCatalogClient = modCatalogClient;
        _modDraftClient = modDraftClient;
        _discovery = discovery;
        _metadataValidator = metadataValidator;
        _modEditService = modEditService;
        _addedFileFinder = addedFileFinder;
        _unityBundleIdentityReader = unityBundleIdentityReader;
        _pathPicker = pathPicker;
        _imageShapeReader = imageShapeReader;
        _clipboardImageReader = clipboardImageReader;
        _pastedImageStorage = pastedImageStorage;
        _categoryClassifier = categoryClassifier;
        _skinShipFinder = skinShipFinder;
        _skinAnimationClassifier = skinAnimationClassifier;
        _modSearch = modSearch;
        _shipService = shipService;
        _shipNameFormatter = shipNameFormatter;
        _previewEditorViewModel = previewEditorViewModel;
        _errorReporter = errorReporter;

        _openPreviewEditorCommand = CreateAsyncCommand(DisplayableText.Actions.ModDetails.OpenPreviewEditor, OpenPreviewEditorAsync, CanOpenEditor);
        _pastePreviewCommand = CreateAsyncCommand(DisplayableText.Actions.ModDetails.PastePreview, PastePreviewAsync, () => _canPastePreview);
        _backCommand = CreateAsyncCommand(DisplayableText.Actions.ModDetails.Leave, GoBackAsync, () => IsEditable);
        _saveCommand = CreateAsyncCommand(DisplayableText.Actions.ModDetails.Save, SaveAsync, CanSave);
        _saveAsNewCommand = CreateAsyncCommand(DisplayableText.Actions.ModDetails.SaveAsNewMod, SaveAsNewAsync, CanSaveAsNew);
        _discardCommand = CreateCommand(DisplayableText.Actions.ModDetails.DiscardChanges, Discard, () => IsEditable);
        _deleteCommand = CreateAsyncCommand(DisplayableText.Actions.ModDetails.Delete, DeleteAsync, () => IsEditable);
        AddTagCommand = CreateCommand(DisplayableText.Actions.ModDetails.AddTag, AddTag);
        RemoveTagCommand = CreateCommand<string>(DisplayableText.Actions.ModDetails.RemoveTag, RemoveTag);
        ChooseNewFilesCommand = CreateAsyncCommand(DisplayableText.Actions.ModDetails.ChooseFilesToAdd, ChooseNewFilesAsync);
        RemoveFileCommand = CreateCommand<GameFileRow>(DisplayableText.Actions.ModDetails.RemoveFile, RemoveFile);
        ChooseUnusedFilesCommand = CreateAsyncCommand(DisplayableText.Actions.ModDetails.ChooseUnusedFilesToAdd, ChooseUnusedFilesAsync);
        RemoveUnusedFileCommand = CreateCommand<UnusedFileRow>(DisplayableText.Actions.ModDetails.RemoveUnusedFile, RemoveUnusedFile);
        ChoosePreviewCommand = CreateAsyncCommand(DisplayableText.Actions.ModDetails.ChoosePreview, ChoosePreviewAsync);
        RemovePreviewCommand = CreateCommand(DisplayableText.Actions.ModDetails.RemovePreview, RemovePreview);
        Ships = new ShipPicker(shipChooser, shipNameFormatter, shipService.Index, errorReporter);
        Ships.Changed += OnShipsChosen;

        // The view model lives as long as the app, so the subscriptions are never removed.
        eventBus.Subscribe<ModEdited>(OnModEdited, EventDelivery.OnMainThread);
        eventBus.Subscribe<ShipsChanged>(OnShipsChanged, EventDelivery.OnMainThread);
        clipboardImageReader.ContentChanged += OnClipboardChanged;
    }

    /// <summary>
    /// Fill the page with the mod of <paramref name="card"/>, before it is shown. <paramref name="previewUri"/> is where
    /// its preview image is, or null when it has none; the image follows once it is loaded. Changes to an earlier mod
    /// are gone.
    /// </summary>
    public void Show(ModCard card, Uri? previewUri)
    {
        int showNumber = ++_showNumber;
        Card = card;
        ShowMod(card.Mod);
        LoadCatalogPreview(previewUri);
        ReadTakenNames(showNumber, card.Mod.Id);
        CheckClipboard();
    }

    /// <summary>
    /// Whether the page may be left: true without unsaved changes, or when the user chooses to discard them, which undoes
    /// them. Not while a save runs.
    /// </summary>
    public async Task<bool> ConfirmLeaveAsync()
    {
        if (!IsEditable)
            return false;

        if (!HasChanges)
            return true;

        bool discards = await _dialogService.ConfirmAsync(
            DisplayableText.ModEditing.LeaveTitle,
            DisplayableText.ModEditing.LeaveMessage(DescribeChanges()),
            DisplayableText.ModEditing.LeaveDiscard,
            DisplayableText.ModEditing.LeaveKeepEditing);
        if (discards)
            Discard();

        return discards;
    }

    /// <summary>
    /// Add the files in <paramref name="paths"/> (files, and the files in game directories below a directory), dropped
    /// on the page or chosen; each gets the game path its bundle names, as <see cref="EditedModDetails.AddFile"/> says. A
    /// file that is not a Unity bundle, or a damaged one, is listed with what is wrong with it, and keeps the mod from
    /// being saved until it is removed (<see cref="EditedModDetails.AddUnusableFile"/>).
    /// </summary>
    public async Task AddFilesAsync(IReadOnlyList<string> paths)
    {
        EditedModDetails? details = _details;
        if (details is null || !IsEditable)
            return;

        IReadOnlyList<string> files;
        try
        {
            files = await Task.Run(() => _addedFileFinder.FindFiles(paths));
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            await _dialogService.AlertAsync(DisplayableText.ModEditing.FilesNotAddedTitle, DisplayableText.ModEditing.FilesNotAdded, DisplayableText.Common.Ok);
            return;
        }

        Dictionary<string, UnityBundleReading> readings = await Task.Run(() => ReadBundles(files));
        if (!IsStillEditing(details))
            return;

        foreach (string file in files)
        {
            UnityBundleReading reading = readings[file];
            if (reading.Identity is not null)
                details.AddFile(file, reading.Identity.GamePath, _categoryClassifier);
            else
                details.AddUnusableFile(file, UnusableFileProblems[reading.Result]);
        }

        FindShips();
        ClassifyAnimation();
        ShowFiles();
        CheckDetails();
    }

    /// <summary>
    /// Keep the files in <paramref name="paths"/>, dropped on the unused files' card or chosen, with the mod as unused
    /// files, each under its name (<see cref="EditedModDetails.AddUnusedFile"/>); directories are left out.
    /// </summary>
    public async Task AddUnusedFilesAsync(IReadOnlyList<string> paths)
    {
        EditedModDetails? details = _details;
        if (details is null || !IsEditable)
            return;

        List<string> files = await Task.Run(() => FindExistingFiles(paths));
        if (!IsStillEditing(details))
            return;

        foreach (string file in files)
            details.AddUnusedFile(file);

        ShowUnusedFiles();
        CheckDetails();
    }

    /// <summary>
    /// The first file in <paramref name="paths"/>, dropped on the preview's card or chosen, becomes the preview, when it
    /// is an image.
    /// </summary>
    public async Task ReplacePreviewAsync(IReadOnlyList<string> paths)
    {
        EditedModDetails? details = _details;
        if (details is null || !IsEditable)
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

        if (!IsStillEditing(details))
            return;

        DeletePastedPreview(details);
        details.ReplacePreview(imagePath);
        _newPreview = new PreviewImage(imageFile, widthPerHeight);
        ShowPreview();
        CheckDetails();
    }

    // The catalog's details of the mod, without changes.
    private void ShowMod(Mod mod)
    {
        DeletePastedPreview(_details);
        _details = new EditedModDetails(mod);
        _newPreview = null;
        _saveFailure = null;
        NewTag = string.Empty;
        ShowSummary(mod);
        ShowDetails();
    }

    private void ShowSummary(Mod mod)
    {
        string kind = string.IsNullOrEmpty(mod.SubCategory) ? mod.Category : DisplayableText.ModDetails.Kind(mod.Category, mod.SubCategory);
        string ships = _shipNameFormatter.FormatNames(mod.ShipIds, _shipService.Index);
        Summary = DisplayableText.ModDetails.Summary(ships, kind, DisplayableText.Mod.FileCount(mod.Files.Count));
    }

    // Every field from the page's copy, and what follows from it.
    private void ShowDetails()
    {
        OnPropertyChanged(nameof(Name));
        Ships.Show(_details?.ShipIds ?? [], _details?.Category ?? string.Empty);
        OnPropertyChanged(nameof(Description));
        OnPropertyChanged(nameof(Authors));
        OnPropertyChanged(nameof(Source));
        Tags = _details?.Tags.ToList() ?? [];
        ShowKind();
        ShowFiles();
        ShowUnusedFiles();
        ShowPreview();
        CheckDetails();
    }

    // By game directory, then by name, so a row keeps its place when its file is replaced; unusable files, which have no
    // game directory, come first, as they need removing.
    private void ShowFiles()
    {
        IEnumerable<GameFileRow> rowQuery =
            from file in _details?.Files ?? []
            orderby file.GameDirectory, file.FileName
            select new GameFileRow(file, ReadSourceLength(file.SourcePath));

        GameFiles = rowQuery.ToList();
        GameFilesTitle = DisplayableText.DesktopLibrary.GameFiles(_gameFiles.Count);
    }

    // By path, so a row keeps its place when its file is replaced.
    private void ShowUnusedFiles()
    {
        IEnumerable<UnusedFileRow> rowQuery =
            from file in _details?.UnusedFiles ?? []
            orderby file.Path
            select new UnusedFileRow(file, ReadSourceLength(file.SourcePath));

        UnusedFiles = rowQuery.ToList();
        UnusedFilesTitle = DisplayableText.DesktopLibrary.UnusedFiles(_unusedFiles.Count);
    }

    // The image as the edit leaves it: the mod server's, the one replacing it, or none.
    private void ShowPreview()
    {
        ModPreviewChange change = _details?.PreviewChange ?? ModPreviewChange.Keep;
        PreviewImage? image = change switch
        {
            ModPreviewChange.Replace => _newPreview,
            ModPreviewChange.Remove => null,
            _ => _catalogPreview
        };

        PreviewWidthPerHeight = image?.WidthPerHeight;
        PreviewZoom = change == ModPreviewChange.Keep && _details is not null ? _details.Mod.PreviewPlacement.DetailsZoom : ModPreviewPlacement.MinimumZoom;
        Preview = image is null ? null : ImageSource.FromStream(() => new MemoryStream(image.File));
        OnPropertyChanged(nameof(HasPreview));
        OnPreviewEditorAvailabilityChanged();

        if (_details is null)
            PreviewText = string.Empty;
        else if (change == ModPreviewChange.Replace)
            PreviewText = _pastedImageStorage.Contains(_details.PreviewSourcePath!) ? DisplayableText.ModEditing.PreviewPasted : DisplayableText.ModEditing.From(_details.PreviewSourcePath!);
        else if (change == ModPreviewChange.Remove)
            PreviewText = DisplayableText.ModEditing.PreviewRemoved;
        else
            PreviewText = _details.Mod.HasPreviewImage ? DisplayableText.ModEditing.PreviewKept : DisplayableText.ModEditing.PreviewNone;
    }

    private void EditDetails(Action<EditedModDetails> edit)
    {
        if (_details is null)
            return;

        edit(_details);
        CheckDetails();
    }

    // The problems, the changes, and whether they can be saved.
    private void CheckDetails()
    {
        Problems = _details is null ? [] : FindProblems(_details);
        _changes = _details?.FindChanges() ?? [];
        OnPropertyChanged(nameof(HasChanges));
        OnPropertyChanged(nameof(ChangesText));
        OnPropertyChanged(nameof(HasSaveFailure));
        OnPropertyChanged(nameof(CanSaveChanges));
        OnPropertyChanged(nameof(CanSaveAsNewMod));
        OnPropertyChanged(nameof(NeedsNameForNewMod));
        _saveCommand.RaiseCanExecuteChanged();
        _saveAsNewCommand.RaiseCanExecuteChanged();
        OnPreviewEditorAvailabilityChanged();
    }

    private void OnPreviewEditorAvailabilityChanged()
    {
        OnPropertyChanged(nameof(CanOpenPreviewEditor));
        _openPreviewEditorCommand.RaiseCanExecuteChanged();
    }

    // The editor works on the mod server's preview as it is, and saves the mod itself.
    private bool CanOpenEditor() =>
        _details is not null && IsEditable && !HasChanges && _details.Mod.HasPreviewImage && _catalogPreview is not null && _catalogPreview.WidthPerHeight is not null;

    private async Task OpenPreviewEditorAsync()
    {
        EditedModDetails? details = _details;
        PreviewImage? preview = _catalogPreview;
        if (details is null || preview is null || preview.WidthPerHeight is not double widthPerHeight || !CanOpenEditor())
            return;

        _previewEditorViewModel.Show(details.Mod, preview.File, widthPerHeight);
        await _navigationService.PushAsync<PreviewEditorViewModel>();
    }

    // The preview editor saved the mod: the page shows it as it is now. A save of the page's own has its result already,
    // and changes on the page stay.
    private void OnModEdited(ModEdited edited)
    {
        if (_details is null || edited.Mod.Id != _details.Mod.Id || _isSaving || HasChanges)
            return;

        Card?.Update(edited.Mod, _shipService.Index);
        ShowMod(edited.Mod);
    }

    // New ships can name the mod's ships, which showed by id until then. Changes on the page stay.
    private void OnShipsChanged(ShipsChanged shipsChanged)
    {
        if (_details is null)
            return;

        Card?.Update(Card.Mod, shipsChanged.Index);
        ShowSummary(_details.Mod);
        Ships.ShowShips(shipsChanged.Index);
    }

    private void OnShipsChosen(object? sender, EventArgs eventArgs) =>
        EditDetails(details => details.ShipIds = Ships.ShipIds.ToList());

    // What follows from whether a save or a delete runs.
    private void OnEditableChanged()
    {
        OnPropertyChanged(nameof(IsEditable));
        OnPropertyChanged(nameof(CanSaveChanges));
        OnPropertyChanged(nameof(CanSaveAsNewMod));
        _backCommand.RaiseCanExecuteChanged();
        _saveCommand.RaiseCanExecuteChanged();
        _saveAsNewCommand.RaiseCanExecuteChanged();
        _discardCommand.RaiseCanExecuteChanged();
        _deleteCommand.RaiseCanExecuteChanged();
        OnPreviewEditorAvailabilityChanged();
    }

    // The name's problem first, then the ships', as the import review has them, then the files'.
    private List<string> FindProblems(EditedModDetails details)
    {
        List<string> problems = [];
        if (_metadataValidator.FindProblems(details.Name).Contains(ModMetadataProblem.NameMissing))
            problems.Add(DisplayableText.ModEditing.ProblemNameMissing);
        else if (_takenNames.Contains(_metadataValidator.NormalizeName(details.Name)))
            problems.Add(DisplayableText.ModEditing.ProblemNameTaken);

        IEnumerable<string> fileProblemQuery =
            from problem in details.FindFileProblems()
            select FileProblemTexts[problem];

        List<string> fileProblems = fileProblemQuery.ToList();

        ModMetadataProblem? shipProblem = _metadataValidator.FindShipProblem(details.Category, details.ShipIds);
        if (shipProblem is not null)
            problems.Add(ShipProblemTexts[shipProblem.Value]);

        problems.AddRange(fileProblems);

        return problems;
    }

    private bool CanSave() =>
        HasChanges && !HasProblems && IsEditable;

    private bool CanSaveAsNew() =>
        CanSave() && HasNewName();

    // Whether the details name the mod other than the catalog does, also in letter case or spaces only.
    private bool HasNewName() =>
        _details is not null && !_metadataValidator.NameComparer.Equals(_metadataValidator.NormalizeName(_details.Name), _metadataValidator.NormalizeName(_details.Mod.Name));

    private Task SaveAsync() =>
        SaveWithAsync(_modEditService.SaveAsync, CanSave, SaveFailureTexts);

    private Task SaveAsNewAsync() =>
        SaveWithAsync(_modEditService.SaveAsNewAsync, CanSaveAsNew, SaveAsNewFailureTexts);

    // Saves the details with saveAsync, the mod server's edit of the mod or the new mod; the page then shows the mod that
    // was saved.
    private async Task SaveWithAsync(
        Func<DiscoveredApi, EditedModDetails, Task<ModEditResult>> saveAsync,
        Func<bool> canSave,
        IReadOnlyDictionary<ModEditOutcome, string> failureTexts)
    {
        EditedModDetails? details = _details;
        if (details is null || !canSave())
            return;

        DiscoveredApi? api = _discovery.State == ApiDiscoveryState.Found ? _discovery.Api : null;
        if (api is null)
        {
            ShowSaveFailure(DisplayableText.ModEditing.SaveNotConnected);
            return;
        }

        int showNumber = _showNumber;
        IsSaving = true;
        _saveFailure = null;
        CheckDetails();
        ModEditResult result;
        try
        {
            result = await saveAsync(api, details);
        }
        finally
        {
            IsSaving = false;
        }

        if (showNumber != _showNumber)
            return;

        if (result.EditedMod is null)
        {
            // The copy left on the mod server has the new name, so it is taken now.
            if (result.Outcome == ModEditOutcome.CopyLeft)
                _takenNames.Add(_metadataValidator.NormalizeName(details.Name));

            ShowSaveFailure(failureTexts[result.Outcome]);
            return;
        }

        // The mod server has the preview the edit left, so it is not loaded again, and a load still under way is dropped.
        if (details.PreviewChange != ModPreviewChange.Keep)
        {
            _catalogPreviewNumber++;
            _catalogPreview = details.PreviewChange == ModPreviewChange.Replace ? _newPreview : null;
        }

        if (result.EditedMod.Id != details.Mod.Id)
        {
            ShowCopy(result.EditedMod);
            return;
        }

        // The library updates its card when it reads the catalog again, but not the card of a copy saved from this page.
        Card?.Update(result.EditedMod, _shipService.Index);
        ShowMod(result.EditedMod);
    }

    // A new mod saved from the page: the page shows it with a card of its own (the library creates its own once it reads
    // the catalog again), and the original's name is taken now.
    private void ShowCopy(Mod copy)
    {
        int showNumber = ++_showNumber;
        Card = new ModCard(copy, _shipService.Index, _modSearch, _shipNameFormatter);
        ShowMod(copy);
        ReadTakenNames(showNumber, copy.Id);
    }

    private void ShowSaveFailure(string failure)
    {
        _saveFailure = failure;
        CheckDetails();
    }

    private void Discard()
    {
        if (_details is not null)
            ShowMod(_details.Mod);
    }

    private async Task GoBackAsync()
    {
        if (await ConfirmLeaveAsync())
            await _navigationService.PopAsync();
    }

    // After asking; unsaved changes go with the mod. Once it is deleted, the page goes back to the library.
    private async Task DeleteAsync()
    {
        EditedModDetails? details = _details;
        if (details is null || !IsEditable)
            return;

        bool deletes = await _dialogService.ConfirmAsync(
            DisplayableText.ModEditing.DeleteTitle,
            DisplayableText.ModEditing.DeleteMessage(details.Mod.Name),
            DisplayableText.ModEditing.Delete,
            DisplayableText.ModEditing.DeleteCancel);
        if (!deletes || !IsStillEditing(details))
            return;

        DiscoveredApi? api = _discovery.State == ApiDiscoveryState.Found ? _discovery.Api : null;
        if (api is null)
        {
            await _dialogService.AlertAsync(DisplayableText.ModEditing.NotDeletedTitle, DisplayableText.ModEditing.DeleteNotConnected, DisplayableText.Common.Ok);
            return;
        }

        _isDeleting = true;
        OnEditableChanged();
        ModDeleteOutcome outcome;
        try
        {
            outcome = await _modEditService.DeleteAsync(api, details.Mod.Id);
        }
        finally
        {
            _isDeleting = false;
            OnEditableChanged();
        }

        if (outcome != ModDeleteOutcome.Deleted)
        {
            await _dialogService.AlertAsync(DisplayableText.ModEditing.NotDeletedTitle, DeleteFailureTexts[outcome], DisplayableText.Common.Ok);
            return;
        }

        Discard();
        await _navigationService.PopAsync();
    }

    // Whether the page still edits these details after something was awaited: the same mod, not discarded or saved, and
    // no save or delete started meanwhile.
    private bool IsStillEditing(EditedModDetails details) =>
        ReferenceEquals(_details, details) && IsEditable;

    // What each file's bundle says about itself; a large LZMA-compressed bundle takes a moment.
    private Dictionary<string, UnityBundleReading> ReadBundles(IReadOnlyList<string> files)
    {
        Dictionary<string, UnityBundleReading> readings = [];
        foreach (string file in files)
            readings[file] = _unityBundleIdentityReader.Read(file);

        return readings;
    }

    // A tag the mod has already, in any letter case, is not added again.
    private void AddTag()
    {
        string tag = NewTag.Trim();
        if (_details is null || tag.Length == 0)
            return;

        if (!_details.Tags.Contains(tag, StringComparer.OrdinalIgnoreCase))
            _details.Tags.Add(tag);

        NewTag = string.Empty;
        Tags = _details.Tags.ToList();
        CheckDetails();
    }

    private void RemoveTag(string tag)
    {
        if (_details is null)
            return;

        _details.Tags.Remove(tag);
        Tags = _details.Tags.ToList();
        CheckDetails();
    }

    private async Task ChooseNewFilesAsync()
    {
        IReadOnlyList<string> paths = await _pathPicker.ChooseFilesAsync();
        if (paths.Count > 0)
            await AddFilesAsync(paths);
    }

    private void RemoveFile(GameFileRow row)
    {
        if (_details is null || !IsEditable)
            return;

        _details.RemoveFile(row.File);
        ClassifyAnimation();
        ShowFiles();
        CheckDetails();
    }

    private async Task ChooseUnusedFilesAsync()
    {
        IReadOnlyList<string> paths = await _pathPicker.ChooseFilesAsync();
        if (paths.Count > 0)
            await AddUnusedFilesAsync(paths);
    }

    private void RemoveUnusedFile(UnusedFileRow row)
    {
        if (_details is null || !IsEditable)
            return;

        _details.RemoveUnusedFile(row.File);
        ShowUnusedFiles();
        CheckDetails();
    }

    // The clipboard's image is handed on as a file, as a chosen one is; a pasted picture's file goes again when it was not
    // used.
    private async Task PastePreviewAsync()
    {
        EditedModDetails? details = _details;
        if (details is null || !IsEditable)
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

        await ReplacePreviewAsync([imagePath]);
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
            CanPastePreview = containsImage;
    }

    private async Task ChoosePreviewAsync()
    {
        string? path = await _pathPicker.ChooseImageAsync();
        if (path is not null)
            await ReplacePreviewAsync([path]);
    }

    private void RemovePreview()
    {
        if (_details is null || !IsEditable)
            return;

        DeletePastedPreview(_details);
        _details.RemovePreview();
        _newPreview = null;
        ShowPreview();
        CheckDetails();
    }

    // A skin that has no ship gets the one its files name, as the importer finds it.
    private void FindShips()
    {
        if (_details is not null && _details.FindShips(_skinShipFinder, _shipService.Index))
            Ships.Show(_details.ShipIds, _details.Category);
    }

    // How a skin is animated follows from the files it will have, as the importer works it out.
    private void ClassifyAnimation()
    {
        if (_details is null)
            return;

        _details.ClassifyAnimation(_skinAnimationClassifier);
        ShowKind();
    }

    private void ShowKind()
    {
        OnPropertyChanged(nameof(CategoryText));
        OnPropertyChanged(nameof(SubCategoryText));
        OnPropertyChanged(nameof(IsAnimated));
    }

    private List<string> DescribeChanges()
    {
        IEnumerable<string> query =
            from change in _changes
            select FieldNames[change];

        return query.ToList();
    }

    // The names of the mod server's other mods and its unfinished uploads, read in the background; until they arrive,
    // a taken name is not marked.
    private void ReadTakenNames(int showNumber, Guid modId)
    {
        _takenNames = [];
        TakenNamesNote = null;
        DiscoveredApi? api = _discovery.State == ApiDiscoveryState.Found ? _discovery.Api : null;
        if (api is null)
        {
            TakenNamesNote = DisplayableText.ModEditing.NotConnected;
            return;
        }

        Task.Run(ReadAsync);

        async Task ReadAsync()
        {
            try
            {
                IReadOnlyList<Mod> libraryMods = await _modCatalogClient.GetModsAsync(api);
                IReadOnlyList<ModDraft> drafts = await _modDraftClient.GetDraftsAsync(api, CancellationToken.None);

                IEnumerable<string> libraryNameQuery =
                    from mod in libraryMods
                    where mod.Id != modId
                    select mod.Name;

                IEnumerable<string> draftNameQuery =
                    from draft in drafts
                    select draft.Name;

                IEnumerable<string> takenNameQuery = libraryNameQuery.Concat(draftNameQuery);
                List<string> takenNames = takenNameQuery.ToList();
                MainThread.BeginInvokeOnMainThread(() => ShowTakenNames(showNumber, takenNames, null));
            }
            catch (Exception exception) when (exception is HttpRequestException or TaskCanceledException or JsonException or ModServerRefusedException)
            {
                MainThread.BeginInvokeOnMainThread(() => ShowTakenNames(showNumber, [], DisplayableText.ModEditing.TakenNamesFailed));
            }
            catch (Exception exception)
            {
                _errorReporter.Report(exception, "Reading the names taken on the mod server");
                MainThread.BeginInvokeOnMainThread(() => ShowTakenNames(showNumber, [], DisplayableText.ModEditing.TakenNamesFailed));
            }
        }
    }

    private void ShowTakenNames(int showNumber, IReadOnlyCollection<string> takenNames, string? note)
    {
        if (showNumber != _showNumber)
            return;

        IEnumerable<string> normalizedNameQuery =
            from name in takenNames
            select _metadataValidator.NormalizeName(name);

        _takenNames = new HashSet<string>(normalizedNameQuery, _metadataValidator.NameComparer);
        TakenNamesNote = note;
        CheckDetails();
    }

    // The mod server's preview, read in the background; until it arrives, the frame stays empty.
    private void LoadCatalogPreview(Uri? previewUri)
    {
        int previewNumber = ++_catalogPreviewNumber;
        _catalogPreview = null;
        ShowPreview();

        if (previewUri is not null)
            Task.Run(LoadAsync);

        async Task LoadAsync()
        {
            try
            {
                byte[] imageFile = await _modCatalogClient.GetPreviewAsync(previewUri);
                double? widthPerHeight = await _imageShapeReader.ReadWidthPerHeightAsync(imageFile);
                MainThread.BeginInvokeOnMainThread(() => ShowCatalogPreview(previewNumber, new PreviewImage(imageFile, widthPerHeight)));
            }
            catch (Exception exception) when (exception is HttpRequestException or TaskCanceledException)
            {
                // The mod server is gone or slow: the page keeps the empty frame, as a card does without its picture.
            }
            catch (Exception exception)
            {
                _errorReporter.Report(exception, "Loading the mod's preview");
            }
        }
    }

    private void ShowCatalogPreview(int previewNumber, PreviewImage image)
    {
        if (previewNumber != _catalogPreviewNumber)
            return;

        _catalogPreview = image;
        ShowPreview();
    }

    // The size of the file on this PC that gives a file its new content; null when there is none, or it was moved or
    // cannot be read.
    private static long? ReadSourceLength(string? sourcePath)
    {
        if (sourcePath is null)
            return null;

        try
        {
            FileInfo source = new FileInfo(sourcePath);
            return source.Exists ? source.Length : null;
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException or ArgumentException or NotSupportedException)
        {
            return null;
        }
    }

    // The paths that are files; directories, and what is gone, are left out.
    private static List<string> FindExistingFiles(IReadOnlyList<string> paths)
    {
        IEnumerable<string> query =
            from path in paths
            where File.Exists(path)
            select path;

        return query.ToList();
    }

    private static List<string> SplitAuthors(string authors)
    {
        IEnumerable<string> query =
            from author in authors.Split(',')
            let trimmedAuthor = author.Trim()
            where trimmedAuthor.Length > 0
            select trimmedAuthor;

        return query.ToList();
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
