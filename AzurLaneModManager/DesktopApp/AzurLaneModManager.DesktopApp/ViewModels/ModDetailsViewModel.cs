using System.Text.Json;
using System.Windows.Input;
using AzurLaneModManager.ApiContract.Discovery;
using AzurLaneModManager.AzurLaneFiles;
using AzurLaneModManager.DesktopApp.ApiIntegration;
using AzurLaneModManager.DesktopApp.ModEditing;
using AzurLaneModManager.DesktopApp.Services;
using AzurLaneModManager.DisplayedTexts;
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
/// <see cref="ReplaceFileAsync"/>, <see cref="ReplacePreviewAsync"/>). A card says what changed, with Discard and Save;
/// Save sends the details to the mod server (<see cref="ModEditService"/>). Leaving with changes asks first
/// (<see cref="ConfirmLeaveAsync"/>).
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
    private readonly PathPicker _pathPicker;
    private readonly ImageShapeReader _imageShapeReader;
    private readonly IErrorReporter _errorReporter;
    private readonly AsyncRelayCommand _backCommand;
    private readonly AsyncRelayCommand _saveCommand;
    private readonly RelayCommand _discardCommand;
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
    private string _previewText = string.Empty;
    private string _summary = string.Empty;
    private IReadOnlyList<string> _tags = [];
    private string _newTag = string.Empty;
    private HashSet<string> _takenNames = [];
    private string? _takenNamesNote;
    private IReadOnlyList<string> _problems = [];
    private IReadOnlyList<ModDetailsField> _changes = [];
    private bool _isSaving;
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
    /// has none or it is still loading. Not the card's picture: a card will show the crop saved in the preview editor, the
    /// details page the whole image with a zoom of its own.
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

            OnPropertyChanged(nameof(IsEditable));
            OnPropertyChanged(nameof(SaveText));
            OnPropertyChanged(nameof(CanSaveChanges));
            _backCommand.RaiseCanExecuteChanged();
            _discardCommand.RaiseCanExecuteChanged();
        }
    }

    /// <summary>
    /// Whether the fields can be changed, discarded or left: not while a save runs, which sends the details they had
    /// when Save was clicked.
    /// </summary>
    public bool IsEditable => !_isSaving;

    public string SaveText => _isSaving ? DisplayableText.ModEditing.Saving : DisplayableText.ModEditing.Save;

    /// <summary>
    /// Whether Save would save now: there are changes, they are valid, and no save runs.
    /// </summary>
    public bool CanSaveChanges => CanSave();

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
    /// Back to the library: the design's back button on the preview (Windows' arrow in the title bar does the same).
    /// With unsaved changes, it asks first.
    /// </summary>
    public ICommand BackCommand => _backCommand;

    /// <summary>
    /// Save the changed details on the mod server, when they are valid.
    /// </summary>
    public ICommand SaveCommand => _saveCommand;

    /// <summary>
    /// Undo every change: the details are the catalog's again.
    /// </summary>
    public ICommand DiscardCommand => _discardCommand;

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

    public ModDetailsViewModel(
        INavigationService navigationService,
        IDialogService dialogService,
        ModCatalogClient modCatalogClient,
        ModDraftClient modDraftClient,
        DesktopApiDiscovery discovery,
        ModMetadataValidator metadataValidator,
        ModEditService modEditService,
        AddedFileFinder addedFileFinder,
        PathPicker pathPicker,
        ImageShapeReader imageShapeReader,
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
        _pathPicker = pathPicker;
        _imageShapeReader = imageShapeReader;
        _errorReporter = errorReporter;

        _backCommand = CreateAsyncCommand("Leaving the mod details", GoBackAsync, () => IsEditable);
        _saveCommand = CreateAsyncCommand("Saving the mod's details", SaveAsync, CanSave);
        _discardCommand = CreateCommand("Discarding the changes to a mod", Discard, () => IsEditable);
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
    }

    /// <summary>
    /// Whether the page may be left: true without unsaved changes, or when the user chooses to discard them, which undoes
    /// them. Not while a save runs.
    /// </summary>
    public async Task<bool> ConfirmLeaveAsync()
    {
        if (_isSaving)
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
    /// on the page or chosen; each gets its game directory as <see cref="EditedModDetails.AddFile"/> says.
    /// </summary>
    public async Task AddFilesAsync(IReadOnlyList<string> paths)
    {
        EditedModDetails? details = _details;
        if (details is null || _isSaving)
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

        if (!IsStillEditing(details))
            return;

        foreach (string file in files)
            details.AddFile(file);

        ShowFiles();
        CheckDetails();
    }

    /// <summary>
    /// Replace the file of <paramref name="row"/> with the first file in <paramref name="paths"/>, dropped on its row or
    /// chosen; a directory does not replace it.
    /// </summary>
    public async Task ReplaceFileAsync(GameFileRow row, IReadOnlyList<string> paths)
    {
        EditedModDetails? details = _details;
        if (details is null || _isSaving)
            return;

        string? file = await Task.Run(() => paths.FirstOrDefault(File.Exists));
        if (file is null || !IsStillEditing(details) || !details.Files.Contains(row.File))
            return;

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
        if (details is null || _isSaving)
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

        details.ReplacePreview(imagePath);
        _newPreview = new PreviewImage(imageFile, widthPerHeight);
        ShowPreview();
        CheckDetails();
    }

    // The catalog's details of the mod, without changes.
    private void ShowMod(Mod mod)
    {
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

    private void ShowFiles()
    {
        IEnumerable<GameFileRow> rowQuery =
            from file in _details?.Files ?? []
            select new GameFileRow(file);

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
        Preview = image is null ? null : ImageSource.FromStream(() => new MemoryStream(image.File));
        OnPropertyChanged(nameof(HasPreview));

        if (_details is null)
            PreviewText = string.Empty;
        else if (change == ModPreviewChange.Replace)
            PreviewText = DisplayableText.ModEditing.From(_details.PreviewSourcePath!);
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
        _saveCommand.RaiseCanExecuteChanged();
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
        HasChanges && !HasProblems && !IsSaving;

    private async Task SaveAsync()
    {
        EditedModDetails? details = _details;
        if (details is null || !CanSave())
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
            result = await _modEditService.SaveAsync(api, details);
        }
        finally
        {
            IsSaving = false;
            _saveCommand.RaiseCanExecuteChanged();
        }

        if (showNumber != _showNumber)
            return;

        if (result.EditedMod is null)
        {
            ShowSaveFailure(SaveFailureTexts[result.Outcome]);
            return;
        }

        // The mod server has the preview the edit left, so it is not loaded again, and a load still under way is dropped.
        if (details.PreviewChange != ModPreviewChange.Keep)
        {
            _catalogPreviewNumber++;
            _catalogPreview = details.PreviewChange == ModPreviewChange.Replace ? _newPreview : null;
        }

        ShowMod(result.EditedMod);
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

    // Whether the page still edits these details after something was awaited: the same mod, not discarded or saved, and
    // no save started meanwhile.
    private bool IsStillEditing(EditedModDetails details) =>
        ReferenceEquals(_details, details) && !_isSaving;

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
        if (_details is null || _isSaving)
            return;

        _details.RemoveFile(row.File);
        ShowFiles();
        CheckDetails();
    }

    private void SelectGameDirectory(object? parameter)
    {
        if (_details is null || _isSaving || parameter is not FilterChip chip || chip.Value is not string gameDirectory)
            return;

        _details.ChooseGameDirectory(gameDirectory);
        ShowFiles();
        CheckDetails();
    }

    private async Task ChoosePreviewAsync()
    {
        string? path = await _pathPicker.ChooseImageAsync();
        if (path is not null)
            await ReplacePreviewAsync([path]);
    }

    private void RemovePreview()
    {
        if (_details is null || _isSaving)
            return;

        _details.RemovePreview();
        _newPreview = null;
        ShowPreview();
        CheckDetails();
    }

    private void SelectCategory(object? parameter)
    {
        if (_details is null || parameter is not FilterChip chip || chip.Value is not string category)
            return;

        // A skin keeps the subcategory it had; the other categories have none.
        _details.Category = category;
        if (category != ModConstants.Categories.Skin)
            _details.SubCategory = null;
        else
            _details.SubCategory ??= _details.Mod.SubCategory;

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
