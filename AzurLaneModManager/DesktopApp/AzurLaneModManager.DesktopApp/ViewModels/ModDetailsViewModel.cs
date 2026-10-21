using System.Text.Json;
using System.Windows.Input;
using AzurLaneModManager.ApiContract.Discovery;
using AzurLaneModManager.AzurLaneFiles;
using AzurLaneModManager.Bundles;
using AzurLaneModManager.DesktopApp.ApiIntegration;
using AzurLaneModManager.DesktopApp.ModEditing;
using AzurLaneModManager.DesktopApp.Services;
using AzurLaneModManager.DesktopApp.Storage;
using AzurLaneModManager.DisplayedTexts;
using AzurLaneModManager.Events;
using AzurLaneModManager.Mods;
using AzurLaneModManager.Mvvm;
using AzurLaneModManager.Ui.Services;
using AzurLaneModManager.Ui.Theme;
using AzurLaneModManager.Ui.ViewModels;

namespace AzurLaneModManager.DesktopApp.ViewModels;

/// <summary>
/// The details of one mod, editable: everything the catalog knows about it, its game files and its preview. The fields
/// edit the page's own copy of the details (<see cref="EditedModDetails"/>), which is checked as the import review checks
/// a mod (<see cref="ModMetadataValidator"/>, and the names taken on the mod server by other mods and unfinished uploads).
/// Each game file can be replaced by a file on this PC or removed, files can be added, and the preview replaced or
/// removed; files and images come from Windows' pickers or are dropped on the page (<see cref="AddFilesAsync"/>,
/// <see cref="ReplaceFileAsync"/>, <see cref="ReplacePreviewAsync"/>), and the preview can be pasted from the clipboard
/// (<see cref="PastePreviewCommand"/>). A card says what changed, with Discard, Save as
/// new mod and Save; Save sends the details to the mod server (<see cref="ModEditService"/>), Save as new mod saves
/// them as a copy of the mod, which the page shows then. Leaving with changes asks first
/// (<see cref="ConfirmLeaveAsync"/>). The mod can be deleted, after asking.
/// </summary>
public sealed class ModDetailsViewModel : ViewModelBase
{
    private static readonly IReadOnlyDictionary<ModMetadataProblem, string> ProblemTexts = new Dictionary<ModMetadataProblem, string>
    {
        [ModMetadataProblem.NameMissing] = DisplayableText.ModEditing.ProblemNameMissing,
        [ModMetadataProblem.CategoryMissing] = DisplayableText.ModEditing.ProblemCategoryMissing,
        [ModMetadataProblem.CategoryUnknown] = DisplayableText.ModEditing.ProblemCategoryUnknown,
        [ModMetadataProblem.SubCategoryMissing] = DisplayableText.ModEditing.ProblemSubCategoryMissing,
        [ModMetadataProblem.SubCategoryUnknown] = DisplayableText.ModEditing.ProblemSubCategoryUnknown
    };

    private static readonly IReadOnlyDictionary<ModFilesProblem, string> FileProblemTexts = new Dictionary<ModFilesProblem, string>
    {
        [ModFilesProblem.FilesMissing] = DisplayableText.ModEditing.ProblemFilesMissing,
        [ModFilesProblem.GameDirectoryMissing] = DisplayableText.ModEditing.ProblemGameDirectoryMissing
    };

    private static readonly IReadOnlyDictionary<ModDetailsField, string> FieldNames = new Dictionary<ModDetailsField, string>
    {
        [ModDetailsField.Name] = DisplayableText.ModEditing.FieldName,
        [ModDetailsField.CharacterOrShip] = DisplayableText.ModEditing.FieldShip,
        [ModDetailsField.Category] = DisplayableText.ModEditing.FieldCategory,
        [ModDetailsField.SubCategory] = DisplayableText.ModEditing.FieldSubCategory,
        [ModDetailsField.Description] = DisplayableText.ModEditing.FieldDescription,
        [ModDetailsField.Authors] = DisplayableText.ModEditing.FieldAuthors,
        [ModDetailsField.Source] = DisplayableText.ModEditing.FieldSource,
        [ModDetailsField.Tags] = DisplayableText.ModEditing.FieldTags,
        [ModDetailsField.Files] = DisplayableText.ModEditing.FieldFiles,
        [ModDetailsField.Preview] = DisplayableText.ModEditing.FieldPreview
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

    private static readonly IReadOnlyList<(string Value, string Label)> Categories =
    [
        (ModConstants.Categories.Skin, DisplayableText.Import.Skin),
        (ModConstants.Categories.LoadingScreen, DisplayableText.Import.LoadingScreen),
        (ModConstants.Categories.LoginScreen, DisplayableText.Import.LoginScreen)
    ];

    private static readonly IReadOnlyList<(string Value, string Label)> SkinSubCategories =
    [
        (ModConstants.SkinSubCategories.Static, DisplayableText.Import.Static),
        (ModConstants.SkinSubCategories.Dynamic, DisplayableText.Import.Dynamic),
        (ModConstants.SkinSubCategories.Live2D, DisplayableText.Import.Live2D)
    ];

    private readonly INavigationService _navigationService;
    private readonly IDialogService _dialogService;
    private readonly ModCatalogClient _modCatalogClient;
    private readonly ModDraftClient _modDraftClient;
    private readonly DesktopApiDiscovery _discovery;
    private readonly ModMetadataValidator _metadataValidator;
    private readonly ModEditService _modEditService;
    private readonly AddedFileFinder _addedFileFinder;
    private readonly UnityBundleSignatureChecker _unityBundleSignatureChecker;
    private readonly PathPicker _pathPicker;
    private readonly ImageShapeReader _imageShapeReader;
    private readonly ClipboardImageReader _clipboardImageReader;
    private readonly PastedImageStorage _pastedImageStorage;
    private readonly SkinAnimationClassifier _skinAnimationClassifier;
    private readonly ModSearch _modSearch;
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

    public string Ship
    {
        get => _details?.CharacterOrShip ?? string.Empty;
        set => EditDetails(details => details.CharacterOrShip = value);
    }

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

    public IReadOnlyList<FilterChip> CategoryChoices { get; }

    /// <summary>
    /// How a skin is animated; only for a skin (<see cref="IsSkin"/>).
    /// </summary>
    public IReadOnlyList<FilterChip> SubCategoryChoices { get; }

    public bool IsSkin => _details?.Category == ModConstants.Categories.Skin;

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
        private set
        {
            if (SetProperty(ref _gameFiles, value))
                OnPropertyChanged(nameof(HasFilesWithoutGameDirectory));
        }
    }

    /// <summary>
    /// Whether an added file has no game directory yet: the choice of one shows (<see cref="GameDirectoryChoices"/>).
    /// </summary>
    public bool HasFilesWithoutGameDirectory => _gameFiles.Any(row => row.File.TargetPath is null);

    /// <summary>
    /// The game directories to put the added files without one in, as the import review offers them.
    /// </summary>
    public IReadOnlyList<FilterChip> GameDirectoryChoices { get; }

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
    /// Choose the file that replaces the <see cref="GameFileRow"/> it is given, with Windows' picker.
    /// </summary>
    public ICommand ChooseReplacementFileCommand { get; }

    /// <summary>
    /// Remove the <see cref="GameFileRow"/> it is given from the mod.
    /// </summary>
    public ICommand RemoveFileCommand { get; }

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
        UnityBundleSignatureChecker unityBundleSignatureChecker,
        PathPicker pathPicker,
        ImageShapeReader imageShapeReader,
        ClipboardImageReader clipboardImageReader,
        PastedImageStorage pastedImageStorage,
        SkinAnimationClassifier skinAnimationClassifier,
        ModSearch modSearch,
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
        _unityBundleSignatureChecker = unityBundleSignatureChecker;
        _pathPicker = pathPicker;
        _imageShapeReader = imageShapeReader;
        _clipboardImageReader = clipboardImageReader;
        _pastedImageStorage = pastedImageStorage;
        _skinAnimationClassifier = skinAnimationClassifier;
        _modSearch = modSearch;
        _previewEditorViewModel = previewEditorViewModel;
        _errorReporter = errorReporter;

        _openPreviewEditorCommand = CreateAsyncCommand("Opening the preview editor", OpenPreviewEditorAsync, CanOpenEditor);
        _pastePreviewCommand = CreateAsyncCommand("Pasting a mod's preview from the clipboard", PastePreviewAsync, () => _canPastePreview);
        _backCommand = CreateAsyncCommand("Leaving the mod details", GoBackAsync, () => IsEditable);
        _saveCommand = CreateAsyncCommand("Saving the mod's details", SaveAsync, CanSave);
        _saveAsNewCommand = CreateAsyncCommand("Saving the mod's details as a new mod", SaveAsNewAsync, CanSaveAsNew);
        _discardCommand = CreateCommand("Discarding the changes to a mod", Discard, () => IsEditable);
        _deleteCommand = CreateAsyncCommand("Deleting a mod", DeleteAsync, () => IsEditable);
        AddTagCommand = CreateCommand("Adding a tag", AddTag);
        RemoveTagCommand = CreateCommand<string>("Removing a tag", RemoveTag);
        ChooseNewFilesCommand = CreateAsyncCommand("Choosing files to add to a mod", ChooseNewFilesAsync);
        ChooseReplacementFileCommand = CreateAsyncCommand<GameFileRow>("Choosing the file that replaces a mod's file", ChooseReplacementFileAsync);
        RemoveFileCommand = CreateCommand<GameFileRow>("Removing a mod's file", RemoveFile);
        ChoosePreviewCommand = CreateAsyncCommand("Choosing a mod's preview", ChoosePreviewAsync);
        RemovePreviewCommand = CreateCommand("Removing a mod's preview", RemovePreview);
        RelayCommand selectCategoryCommand = new RelayCommand(SelectCategory, null, errorReporter, "Choosing a mod's category");
        RelayCommand selectSubCategoryCommand = new RelayCommand(SelectSubCategory, null, errorReporter, "Choosing a skin's subcategory");
        RelayCommand selectGameDirectoryCommand = new RelayCommand(SelectGameDirectory, null, errorReporter, "Choosing an added file's game directory");
        CategoryChoices = CreateChoices(Categories, selectCategoryCommand);
        SubCategoryChoices = CreateChoices(SkinSubCategories, selectSubCategoryCommand);

        IEnumerable<(string Value, string Label)> gameDirectoryQuery =
            from gameDirectory in KnownGameDirectories.Names
            select (gameDirectory, gameDirectory);

        GameDirectoryChoices = CreateChoices(gameDirectoryQuery, selectGameDirectoryCommand);

        // The view model lives as long as the app, so the subscriptions are never removed.
        eventBus.Subscribe<ModEdited>(OnModEdited, EventDelivery.OnMainThread);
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
    /// on the page or chosen; each gets its game directory as <see cref="EditedModDetails.AddFile"/> says. A file that is
    /// not a Unity bundle is not added, and the user is told which.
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

        HashSet<string> notBundles = await Task.Run(() => FindNotBundles(files));
        if (!IsStillEditing(details))
            return;

        foreach (string file in files)
        {
            if (!notBundles.Contains(file))
                details.AddFile(file);
        }

        ShowFiles();
        CheckDetails();

        if (notBundles.Count > 0)
            await _dialogService.AlertAsync(DisplayableText.ModEditing.NotGameFilesTitle, DisplayableText.ModEditing.NotGameFilesAdded(FileNamesOf(files, notBundles)), DisplayableText.Common.Ok);
    }

    /// <summary>
    /// Replace the file of <paramref name="row"/> with the first file in <paramref name="paths"/>, dropped on its row or
    /// chosen; a directory does not replace it, nor does a file that is not a Unity bundle (the user is told).
    /// </summary>
    public async Task ReplaceFileAsync(GameFileRow row, IReadOnlyList<string> paths)
    {
        EditedModDetails? details = _details;
        if (details is null || !IsEditable)
            return;

        string? file = await Task.Run(() => paths.FirstOrDefault(File.Exists));
        if (file is null)
            return;

        // A file that cannot be read is left to the save, which says so.
        bool isNotBundle = await Task.Run(() => _unityBundleSignatureChecker.Check(file) == UnityBundleCheck.NotBundle);
        if (!IsStillEditing(details) || !details.Files.Contains(row.File))
            return;

        if (isNotBundle)
        {
            await _dialogService.AlertAsync(DisplayableText.ModEditing.NotGameFilesTitle, DisplayableText.ModEditing.NotGameFileReplacing(Path.GetFileName(file)), DisplayableText.Common.Ok);
            return;
        }

        details.ReplaceFile(row.File, file);
        ShowFiles();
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
        string kind = string.IsNullOrEmpty(mod.SubCategory) ? mod.Category : DisplayableText.ModDetails.Kind(mod.Category, mod.SubCategory);
        Summary = DisplayableText.ModDetails.Summary(mod.CharacterOrShip, kind, DisplayableText.Mod.FileCount(mod.Files.Count));
        ShowDetails();
    }

    // Every field from the page's copy, and what follows from it.
    private void ShowDetails()
    {
        OnPropertyChanged(nameof(Name));
        OnPropertyChanged(nameof(Ship));
        OnPropertyChanged(nameof(Description));
        OnPropertyChanged(nameof(Authors));
        OnPropertyChanged(nameof(Source));
        Tags = _details?.Tags.ToList() ?? [];
        ShowKind();
        ShowFiles();
        ShowPreview();
        CheckDetails();
    }

    // By game directory, then by name, so a row keeps its place when its file is replaced; files without a game directory
    // yet come first, as they need one.
    private void ShowFiles()
    {
        IEnumerable<GameFileRow> rowQuery =
            from file in _details?.Files ?? []
            orderby file.GameDirectory, file.FileName
            select new GameFileRow(file, ReadSourceLength(file));

        GameFiles = rowQuery.ToList();
        GameFilesTitle = DisplayableText.DesktopLibrary.GameFiles(_gameFiles.Count);

        foreach (FilterChip chip in GameDirectoryChoices)
            chip.IsSelected = false;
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

        Card?.Update(edited.Mod);
        ShowMod(edited.Mod);
    }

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

    // The name's problem first, then the kind's, as the import review has them, then the files'.
    private List<string> FindProblems(EditedModDetails details)
    {
        List<string> problems = [];
        IReadOnlyList<ModMetadataProblem> metadataProblems = _metadataValidator.FindProblems(details.Name, details.Category, details.SubCategory);
        if (metadataProblems.Contains(ModMetadataProblem.NameMissing))
            problems.Add(DisplayableText.ModEditing.ProblemNameMissing);
        else if (_takenNames.Contains(_metadataValidator.NormalizeName(details.Name)))
            problems.Add(DisplayableText.ModEditing.ProblemNameTaken);

        IEnumerable<string> kindProblemQuery =
            from problem in metadataProblems
            where problem != ModMetadataProblem.NameMissing
            select ProblemTexts[problem];

        IEnumerable<string> fileProblemQuery =
            from problem in details.FindFileProblems()
            select FileProblemTexts[problem];

        List<string> kindProblems = kindProblemQuery.ToList();
        List<string> fileProblems = fileProblemQuery.ToList();
        problems.AddRange(kindProblems);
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
        Card?.Update(result.EditedMod);
        ShowMod(result.EditedMod);
    }

    // A new mod saved from the page: the page shows it with a card of its own (the library makes its own once it reads
    // the catalog again), and the original's name is taken now.
    private void ShowCopy(Mod copy)
    {
        int showNumber = ++_showNumber;
        Card = new ModCard(copy, _modSearch);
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

    // Only each file's first bytes are read. A file that cannot be read is left to the save, which says so.
    private HashSet<string> FindNotBundles(IReadOnlyList<string> files)
    {
        IEnumerable<string> query =
            from file in files
            where _unityBundleSignatureChecker.Check(file) == UnityBundleCheck.NotBundle
            select file;

        return query.ToHashSet();
    }

    // In the order they were dropped or chosen.
    private static List<string> FileNamesOf(IReadOnlyList<string> files, HashSet<string> chosen)
    {
        IEnumerable<string> query =
            from file in files
            where chosen.Contains(file)
            select Path.GetFileName(file);

        return query.ToList();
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

    private async Task ChooseReplacementFileAsync(GameFileRow row)
    {
        string? path = await _pathPicker.ChooseFileAsync();
        if (path is not null)
            await ReplaceFileAsync(row, [path]);
    }

    private void RemoveFile(GameFileRow row)
    {
        if (_details is null || !IsEditable)
            return;

        _details.RemoveFile(row.File);
        ShowFiles();
        CheckDetails();
    }

    private void SelectGameDirectory(object? parameter)
    {
        if (_details is null || !IsEditable || parameter is not FilterChip chip || chip.Value is not string gameDirectory)
            return;

        _details.ChooseGameDirectory(gameDirectory);
        ShowFiles();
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

    private void SelectCategory(object? parameter)
    {
        if (_details is null || parameter is not FilterChip chip || chip.Value is not string category)
            return;

        // A skin keeps the subcategory it had, or else gets the one its bundles show; the other categories have none.
        _details.Category = category;
        if (category != ModConstants.Categories.Skin)
        {
            _details.SubCategory = null;
        }
        else if (string.IsNullOrEmpty(_details.SubCategory))
        {
            string? serverSubCategory = _details.Mod.SubCategory;
            _details.SubCategory = string.IsNullOrEmpty(serverSubCategory)
                ? _skinAnimationClassifier.Classify(_details.Files.Select(file => file.GameDirectory))
                : serverSubCategory;
        }

        ShowKind();
        CheckDetails();
    }

    private void SelectSubCategory(object? parameter)
    {
        if (_details is null || parameter is not FilterChip chip || chip.Value is not string subCategory)
            return;

        _details.SubCategory = subCategory;
        ShowKind();
        CheckDetails();
    }

    private void ShowKind()
    {
        foreach (FilterChip chip in CategoryChoices)
            chip.IsSelected = Equals(chip.Value, _details?.Category);

        foreach (FilterChip chip in SubCategoryChoices)
            chip.IsSelected = Equals(chip.Value, _details?.SubCategory);

        OnPropertyChanged(nameof(IsSkin));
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

    // The size of the file on this PC that gives the game file its new content; null when there is none, or it was moved
    // or cannot be read.
    private static long? ReadSourceLength(EditedModFile file)
    {
        if (file.SourcePath is null)
            return null;

        try
        {
            FileInfo source = new FileInfo(file.SourcePath);
            return source.Exists ? source.Length : null;
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException or ArgumentException or NotSupportedException)
        {
            return null;
        }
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

    private static IReadOnlyList<FilterChip> CreateChoices(IEnumerable<(string Value, string Label)> choices, ICommand selectCommand)
    {
        IEnumerable<FilterChip> query =
            from choice in choices
            select new FilterChip(choice.Label, choice.Value, AppColors.AccentAction, selectCommand);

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
