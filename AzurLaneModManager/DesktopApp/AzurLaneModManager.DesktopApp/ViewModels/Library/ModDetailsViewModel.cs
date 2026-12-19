using System.Text.Json;
using System.Windows.Input;
using AzurLaneModManager.ApiContract.Mods;
using AzurLaneModManager.ApiSearch.Discovery;
using AzurLaneModManager.DesktopApp.ApiIntegration.Clients;
using AzurLaneModManager.DesktopApp.ApiIntegration.Discovery;
using AzurLaneModManager.DesktopApp.ModEditing;
using AzurLaneModManager.DesktopApp.ModEditing.Details;
using AzurLaneModManager.DesktopApp.ModEditing.Events;
using AzurLaneModManager.DesktopApp.ModEditing.Results;
using AzurLaneModManager.DesktopApp.Services;
using AzurLaneModManager.DesktopApp.ViewModels.ShipsAndCharacters;
using AzurLaneModManager.DisplayedTexts;
using AzurLaneModManager.Events;
using AzurLaneModManager.FetchableResources;
using AzurLaneModManager.ModGroups;
using AzurLaneModManager.Mods;
using AzurLaneModManager.Mods.Groups;
using AzurLaneModManager.Mods.Classification;
using AzurLaneModManager.Mods.Validation;
using AzurLaneModManager.Mvvm;
using AzurLaneModManager.ShipsAndCharacters;
using AzurLaneModManager.Ui.Services;
using AzurLaneModManager.Ui.ViewModels;

namespace AzurLaneModManager.DesktopApp.ViewModels.Library;

/// <summary>
/// The details of one mod, editable: everything the catalog knows about it, its game files and its preview.
/// The fields edit the page's own copy of the details (<see cref="EditedModDetails"/>), which is checked as the import review checks a mod
///  (<see cref="ModMetadataValidator"/>, and the names taken on the mod server by other mods and unfinished uploads).
/// Files can be added, each to the game path its bundle names (replacing the mod's file with that path), game files removed, unused files added and removed, and
///  the preview replaced or removed; files and images come from Windows' pickers or are dropped on the page (<see cref="AddFilesAsync"/>,
///  <see cref="AddUnusedFilesAsync"/>, <see cref="ModDetailsPreview.ReplaceAsync"/>), and the preview can be pasted from the clipboard
///  (<see cref="ModDetailsPreview.PasteCommand"/>).
/// A card says what changed, with Discard, Save as new mod and Save; Save sends the details to the mod server (<see cref="ModEditService"/>), Save as new mod saves
///  them as a copy of the mod, which the page shows then.
/// Leaving with changes asks first
/// (<see cref="ConfirmLeaveAsync"/>).
/// The mod can be deleted, after asking.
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

    private static readonly IReadOnlyDictionary<ModDetailsField, string> FieldNames = new Dictionary<ModDetailsField, string>
    {
        [ModDetailsField.Name] = DisplayableText.ModEditing.FieldName,
        [ModDetailsField.ShipsOrCharacters] = DisplayableText.ModEditing.FieldShipsOrCharacters,
        [ModDetailsField.Category] = DisplayableText.ModEditing.FieldCategory,
        [ModDetailsField.SubCategory] = DisplayableText.ModEditing.FieldSubCategory,
        [ModDetailsField.Description] = DisplayableText.ModEditing.FieldDescription,
        [ModDetailsField.Authors] = DisplayableText.ModEditing.FieldAuthors,
        [ModDetailsField.Source] = DisplayableText.ModEditing.FieldSource,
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

    private readonly INavigationService _navigationService;
    private readonly IDialogService _dialogService;
    private readonly TakenNameReader _takenNameReader;
    private readonly DesktopApiDiscovery _discovery;
    private readonly ModMetadataValidator _metadataValidator;
    private readonly ModEditService _modEditService;
    private readonly ModGroupClient _modGroupClient;
    private readonly ModGroupService _modGroupService;
    private readonly EditedModFileAdder _fileAdder;
    private readonly PathPicker _pathPicker;
    private readonly SkinAnimationClassifier _skinAnimationClassifier;
    private readonly ModSearch _modSearch;
    private readonly ShipOrCharacterNameFormatter _shipOrCharacterNameFormatter;
    private readonly ModCategoryNamer _categoryNamer;
    private readonly IErrorReporter _errorReporter;
    private readonly ModDirectoryClient _modDirectoryClient;
    private readonly DirectoryOpener _directoryOpener;
    private readonly AsyncRelayCommand _backCommand;
    private readonly AsyncRelayCommand _saveCommand;
    private readonly AsyncRelayCommand _saveAsNewCommand;
    private readonly RelayCommand _discardCommand;
    private readonly AsyncRelayCommand _deleteCommand;
    private EditedModDetails? _details;
    private ModCard? _card;
    // One per mod the page is given, cancelled when it is given the next (also the same mod opened again): what is still read for the earlier one stops, and answers
    //  that arrive after the page moved on are dropped.
    // A cancelled one is not disposed, since a request that was given its token may still hold it.
    private CancellationTokenSource _showCancellation = new CancellationTokenSource();
    private string _summary = string.Empty;
    private HashSet<string> _takenNames = [];
    private string? _takenNamesNote;
    private bool _isModDirectoryOnThisPc;
    private IReadOnlyList<string> _problems = [];
    private IReadOnlyList<ModDetailsField> _changes = [];
    private bool _isSaving;
    private bool _isDeleting;
    private string? _saveFailure;
    // The last save stopped because other mods of a group change the same game files: those mods, which the next save removes, and the text that asks for it.
    // Any change to the details asks again.
    private IReadOnlyList<ModGroupOverlap>? _groupOverlaps;
    private string? _groupOverlapText;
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
    /// The mod's preview, as the page's copy leaves it.
    /// </summary>
    public ModDetailsPreview Preview { get; }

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
    public ShipOrCharacterPicker ShipsAndCharacters { get; }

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
        _details is null ? string.Empty : _categoryNamer.NameCategory(_details.Category);

    /// <summary>
    /// How a skin or a character painting is animated, "Live2D", as its files show; only for those (<see cref="IsAnimated"/>).
    /// </summary>
    public string SubCategoryText =>
        _categoryNamer.NameSubCategory(_details?.SubCategory);

    /// <summary>
    /// Whether the mod is a skin or a character painting, which are animated (<see cref="ModConstants.AnimatedCategories"/>).
    /// </summary>
    public bool IsAnimated => _details is not null && ModConstants.AnimatedCategories.Contains(_details.Category);

    /// <summary>
    /// Why the names taken on the mod server are not checked (not connected, or they could not be read); null when they are.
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
    /// Whether the mod server runs on this PC, so the mod's directory can be opened in the Explorer (<see cref="OpenModDirectoryCommand"/>).
    /// </summary>
    public bool IsModDirectoryOnThisPc
    {
        get => _isModDirectoryOnThisPc;
        private set => SetProperty(ref _isModDirectoryOnThisPc, value);
    }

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
    /// "Unsaved changes: description, authors", or why the last save did not get through.
    /// </summary>
    public string ChangesText => _saveFailure ?? _groupOverlapText ?? DisplayableText.ModEditing.Changes(DescribeChanges());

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
    /// Whether the fields can be changed, discarded or left, and the mod deleted: not while a save runs, which sends the details they had when Save was clicked, nor
    ///  while the mod is being deleted.
    /// </summary>
    public bool IsEditable => !_isSaving && !_isDeleting;

    public string SaveText => _isSaving ? DisplayableText.ModEditing.Saving : _groupOverlaps is null ? DisplayableText.ModEditing.Save : DisplayableText.ModGroups.Replace;

    /// <summary>
    /// The heart next to the name, and what a change of the favourites has to say.
    /// </summary>
    public FavouritesViewModel Favourites { get; }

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
    /// Save the changed details as a new mod, when they are valid and have a name of their own: the mod is copied and the copy changed, and the page shows the copy.
    /// The mod stays as it was.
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

    /// <summary>
    /// Read the ships again when the mod server has another version of them, for when a ship is about to be chosen; the details show them once read.
    /// </summary>
    public ICommand CheckShipAndCharacterListsCommand { get; }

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
    /// Open the mod's directory in the Explorer, asking the mod server where it is now (a new name moves it).
    /// </summary>
    public ICommand OpenModDirectoryCommand { get; }

    /// <summary>
    /// See <see cref="Navigation.ILeaveConfirmation.UnsavedChanges"/>.
    /// </summary>
    public string? UnsavedChanges => HasChanges ? DisplayableText.Close.ModDetailsNotSaved : null;

    public ModDetailsViewModel(
        INavigationService navigationService,
        IDialogService dialogService,
        TakenNameReader takenNameReader,
        DesktopApiDiscovery discovery,
        ModMetadataValidator metadataValidator,
        ModEditService modEditService,
        ModGroupClient modGroupClient,
        ModGroupService modGroupService,
        FavouritesViewModel favourites,
        EditedModFileAdder fileAdder,
        PathPicker pathPicker,
        SkinAnimationClassifier skinAnimationClassifier,
        ModSearch modSearch,
        FetchableResourceVersionService fetchableResourceVersionService,
        ModShipOrCharacterChooser shipOrCharacterChooser,
        ShipOrCharacterNameFormatter shipOrCharacterNameFormatter,
        ModCategoryNamer categoryNamer,
        ModDetailsPreview preview,
        ModDirectoryClient modDirectoryClient,
        DirectoryOpener directoryOpener,
        IEventBus eventBus,
        IErrorReporter errorReporter,
        ICommandFailureHandler commandFailureHandler)
        : base(errorReporter, commandFailureHandler)
    {
        _navigationService = navigationService;
        _dialogService = dialogService;
        _takenNameReader = takenNameReader;
        _discovery = discovery;
        _metadataValidator = metadataValidator;
        _modEditService = modEditService;
        _modGroupClient = modGroupClient;
        _modGroupService = modGroupService;
        Favourites = favourites;
        _fileAdder = fileAdder;
        _pathPicker = pathPicker;
        _skinAnimationClassifier = skinAnimationClassifier;
        _modSearch = modSearch;
        _shipOrCharacterNameFormatter = shipOrCharacterNameFormatter;
        _categoryNamer = categoryNamer;
        _errorReporter = errorReporter;
        _modDirectoryClient = modDirectoryClient;
        _directoryOpener = directoryOpener;
        Preview = preview;

        _backCommand = CreateAsyncCommand(DisplayableText.Actions.ModDetails.Leave, GoBackAsync, () => IsEditable);
        _saveCommand = CreateAsyncCommand(DisplayableText.Actions.ModDetails.Save, SaveAsync, CanSave);
        _saveAsNewCommand = CreateAsyncCommand(DisplayableText.Actions.ModDetails.SaveAsNewMod, SaveAsNewAsync, CanSaveAsNew);
        _discardCommand = CreateCommand(DisplayableText.Actions.ModDetails.DiscardChanges, Discard, () => IsEditable);
        _deleteCommand = CreateAsyncCommand(DisplayableText.Actions.ModDetails.Delete, DeleteAsync, () => IsEditable);
        CheckShipAndCharacterListsCommand = CreateAsyncCommand(DisplayableText.Actions.ModDetails.CheckShipAndCharacterLists, fetchableResourceVersionService.CheckAsync);
        ChooseNewFilesCommand = CreateAsyncCommand(DisplayableText.Actions.ModDetails.ChooseFilesToAdd, ChooseNewFilesAsync);
        RemoveFileCommand = CreateCommand<GameFileRow>(DisplayableText.Actions.ModDetails.RemoveFile, RemoveFile);
        ChooseUnusedFilesCommand = CreateAsyncCommand(DisplayableText.Actions.ModDetails.ChooseUnusedFilesToAdd, ChooseUnusedFilesAsync);
        RemoveUnusedFileCommand = CreateCommand<UnusedFileRow>(DisplayableText.Actions.ModDetails.RemoveUnusedFile, RemoveUnusedFile);
        OpenModDirectoryCommand = CreateAsyncCommand(DisplayableText.Actions.ModDetails.OpenModDirectory, OpenModDirectoryAsync);
        ShipsAndCharacters = new ShipOrCharacterPicker(shipOrCharacterChooser, shipOrCharacterNameFormatter, errorReporter);
        ShipsAndCharacters.Changed += OnShipsOrCharactersChosen;
        Preview.Changed += OnPreviewChanged;

        // The view model lives as long as the app, so the subscriptions are never removed.
        eventBus.Subscribe<ModEdited>(OnModEdited, EventDelivery.OnMainThread);
        eventBus.Subscribe<ModGroupsChanged>(OnModGroupsChanged, EventDelivery.OnMainThread);
        eventBus.Subscribe<ShipsAndCharactersChanged>(OnShipsAndCharactersChanged, EventDelivery.OnMainThread);
    }

    /// <summary>
    /// Fill the page with the mod of <paramref name="card"/>, before it is shown.
    /// <paramref name="previewUri"/> is where its preview image is, or null when it has none; the image follows once it is loaded.
    /// Changes to an earlier mod are gone.
    /// </summary>
    public void Show(ModCard card, Uri? previewUri)
    {
        CancellationToken cancellationToken = StartShowing();
        Card = card;
        ShowMod(card.Mod);
        Preview.Load(previewUri);
        ReadTakenNames(card.Mod.Id, cancellationToken);
        ReadWhetherModDirectoryIsOnThisPc(card.Mod.Id, cancellationToken);
    }

    /// <summary>
    /// Whether the page may be left: true without unsaved changes, or when the user chooses to discard them, which undoes them.
    /// Not while a save runs.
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
    /// Add the files in <paramref name="paths"/> (files, and the files in game directories below a directory), dropped on the page or chosen, as
    ///  <see cref="EditedModFileAdder.AddFiles"/> says.
    /// Each gets the game path its bundle names; a file that is not a Unity bundle, or a damaged one, is listed with what is wrong with it, and keeps the mod from
    ///  being saved until it is removed.
    /// </summary>
    public async Task AddFilesAsync(IReadOnlyList<string> paths)
    {
        EditedModDetails? details = _details;
        if (details is null || !IsEditable)
            return;

        IReadOnlyList<AddedFileReading> readings;
        try
        {
            readings = await Task.Run(() => _fileAdder.ReadFiles(paths));
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            await _dialogService.AlertAsync(DisplayableText.ModEditing.FilesNotAddedTitle, DisplayableText.ModEditing.FilesNotAdded, DisplayableText.Common.Ok);
            return;
        }

        if (!IsStillEditing(details))
            return;

        if (_fileAdder.AddFiles(details, readings))
            ShipsAndCharacters.Show(details.ShipOrCharacterIds, details.Category);

        ShowKind();
        ShowFiles();
        CheckChangedDetails();
    }

    /// <summary>
    /// Keep the files in <paramref name="paths"/>, dropped on the unused files' card or chosen, with the mod as unused files, each under its name
    ///  (<see cref="EditedModFileAdder.AddUnusedFiles"/>).
    /// Directories are left out.
    /// </summary>
    public async Task AddUnusedFilesAsync(IReadOnlyList<string> paths)
    {
        EditedModDetails? details = _details;
        if (details is null || !IsEditable)
            return;

        IReadOnlyList<string> files = await Task.Run(() => _fileAdder.FindUnusedFiles(paths));
        if (!IsStillEditing(details))
            return;

        _fileAdder.AddUnusedFiles(details, files);
        ShowUnusedFiles();
        CheckChangedDetails();
    }

    // The catalog's details of the mod, without changes.
    private void ShowMod(Mod mod)
    {
        _details = new EditedModDetails(mod);
        Preview.Show(_details);
        _saveFailure = null;
        ForgetGroupOverlaps();
        ShowSummary(mod);
        ShowDetails();
    }

    private void ShowSummary(Mod mod)
    {
        string kind = _categoryNamer.NameKind(mod.Category, mod.SubCategory);
        string ships = _shipOrCharacterNameFormatter.FormatNames(mod.ShipOrCharacterIds);
        Summary = DisplayableText.ModDetails.Summary(ships, kind, DisplayableText.Mod.FileCount(mod.Files.Count));
    }

    // Every field from the page's copy, and what follows from it.
    private void ShowDetails()
    {
        OnPropertyChanged(nameof(Name));
        ShipsAndCharacters.Show(_details?.ShipOrCharacterIds ?? [], _details?.Category ?? string.Empty);
        OnPropertyChanged(nameof(Description));
        OnPropertyChanged(nameof(Authors));
        OnPropertyChanged(nameof(Source));
        ShowKind();
        ShowFiles();
        ShowUnusedFiles();
        CheckDetails();
    }

    // By game directory, then by name, so a row keeps its place when its file is replaced; unusable files, which have no game directory, come first, as they need removing.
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

    private void EditDetails(Action<EditedModDetails> edit)
    {
        if (_details is null)
            return;

        edit(_details);
        CheckChangedDetails();
    }

    // After any change to the details: what the user was asked about an overlap may no longer hold, so the next save asks again.
    private void CheckChangedDetails()
    {
        ForgetGroupOverlaps();
        CheckDetails();
    }

    private void ForgetGroupOverlaps()
    {
        _groupOverlaps = null;
        _groupOverlapText = null;
    }

    // The problems, the changes, and whether they can be saved.
    private void CheckDetails()
    {
        Problems = _details is null ? [] : FindProblems(_details);
        _changes = _details?.FindChanges() ?? [];
        OnPropertyChanged(nameof(HasChanges));
        OnPropertyChanged(nameof(ChangesText));
        OnPropertyChanged(nameof(HasSaveFailure));
        OnPropertyChanged(nameof(SaveText));
        OnPropertyChanged(nameof(CanSaveChanges));
        OnPropertyChanged(nameof(CanSaveAsNewMod));
        OnPropertyChanged(nameof(NeedsNameForNewMod));
        _saveCommand.RaiseCanExecuteChanged();
        _saveAsNewCommand.RaiseCanExecuteChanged();
        Preview.ShowPageState(IsEditable, HasChanges);
    }

    // The preview editor saved the mod: the page shows it as it is now.
    // A save of the page's own has its result already, and changes on the page stay.
    private void OnModEdited(ModEdited edited)
    {
        if (_details is null || edited.Mod.Id != _details.Mod.Id || _isSaving || HasChanges)
            return;

        Card?.Update(edited.Mod);
        ShowMod(edited.Mod);
    }

    // New ships can name the mod's ships, which showed by id until then.
    // Changes on the page stay.
    private void OnShipsAndCharactersChanged(ShipsAndCharactersChanged change)
    {
        if (_details is null)
            return;

        Card?.Update(Card.Mod);
        ShowSummary(_details.Mod);
        ShipsAndCharacters.ShowShipsAndCharacters();
    }

    private void OnShipsOrCharactersChosen(object? sender, EventArgs eventArgs) =>
        EditDetails(details => details.ShipOrCharacterIds = ShipsAndCharacters.ShipOrCharacterIds.ToList());

    private void OnPreviewChanged(object? sender, EventArgs eventArgs) =>
        CheckChangedDetails();

    // The library updates the hearts of its own cards, but not that of a copy saved from this page.
    private void OnModGroupsChanged(ModGroupsChanged change)
    {
        if (Card is not null)
            Card.IsFavourite = _modGroupService.IsFavourite(Card.Id);

        // The mods a save would take out of the favourites may be others now.
        if (_groupOverlaps is not null)
            CheckChangedDetails();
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
        Preview.ShowPageState(IsEditable, HasChanges);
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

        ModMetadataProblem? shipProblem = _metadataValidator.FindShipProblem(details.Category, details.ShipOrCharacterIds);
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

    // With the overlaps the user was asked about, if the last save stopped for them: saving again agrees to them.
    private Task SaveAsync()
    {
        IReadOnlyList<ModGroupOverlap>? agreedGroupOverlaps = _groupOverlaps;

        return SaveWithAsync(SaveModAsync, CanSave, SaveFailureTexts);

        Task<ModEditResult> SaveModAsync(DiscoveredApi api, EditedModDetails details) =>
            _modEditService.SaveAsync(api, details, agreedGroupOverlaps);
    }

    private Task SaveAsNewAsync() =>
        SaveWithAsync(_modEditService.SaveAsNewAsync, CanSaveAsNew, SaveAsNewFailureTexts);

    // Saves the details with saveAsync, the mod server's edit of the mod or the new mod; the page then shows the mod that was saved.
    private async Task SaveWithAsync(
        Func<DiscoveredApi, EditedModDetails, Task<ModEditResult>> saveAsync,
        Func<bool> canSave,
        IReadOnlyDictionary<ModEditOutcome, string> failureTexts)
    {
        EditedModDetails? details = _details;
        if (details is null || !canSave())
            return;

        DiscoveredApi? api = _discovery.Api;
        if (api is null)
        {
            ShowSaveFailure(DisplayableText.ModEditing.SaveNotConnected);
            return;
        }

        // Only checked: a save stopped halfway is not wanted.
        CancellationToken showCancellationToken = _showCancellation.Token;
        IsSaving = true;
        _saveFailure = null;
        ForgetGroupOverlaps();
        CheckDetails();
        ModEditResult result;
        string? groupOverlapText = null;
        try
        {
            result = await saveAsync(api, details);
            if (result.Outcome == ModEditOutcome.OverlapsInGroup)
                groupOverlapText = await DescribeGroupOverlapsAsync(api, result.GroupOverlaps);
        }
        finally
        {
            IsSaving = false;
        }

        if (showCancellationToken.IsCancellationRequested)
            return;

        if (groupOverlapText is not null)
        {
            _groupOverlaps = result.GroupOverlaps;
            _groupOverlapText = groupOverlapText;
            CheckDetails();
            return;
        }

        if (result.EditedMod is null)
        {
            // The copy left on the mod server has the new name, so it is taken now.
            if (result.Outcome == ModEditOutcome.CopyLeft)
                _takenNames.Add(_metadataValidator.NormalizeName(details.Name));

            // An overlap whose mods could not be read is not here: the mod server failed in between.
            ShowSaveFailure(failureTexts.GetValueOrDefault(result.Outcome, DisplayableText.ModEditing.SaveFailed));
            return;
        }

        Preview.KeepSaved(details);
        if (result.EditedMod.Id != details.Mod.Id)
        {
            ShowCopy(result.EditedMod);
            return;
        }

        // The library updates its card when it reads the catalog again, but not the card of a copy saved from this page.
        Card?.Update(result.EditedMod);
        ShowMod(result.EditedMod);
    }

    // What saving would take out of which group, or null when the mod server could not say which mods those are.
    private async Task<string?> DescribeGroupOverlapsAsync(DiscoveredApi api, IReadOnlyList<ModGroupOverlap> groupOverlaps)
    {
        try
        {
            List<string> parts = [DisplayableText.ModGroups.NotSavedYet];
            foreach (ModGroupOverlap groupOverlap in groupOverlaps)
            {
                IReadOnlyList<Mod> mods = await _modGroupClient.FindModsAsync(api, groupOverlap.ModIds, CancellationToken.None);
                string groupName = _modGroupService.Groups.FirstOrDefault(group => group.Id == groupOverlap.GroupId)?.Name ?? string.Empty;
                parts.Add(DisplayableText.ModGroups.SavingRemoves(groupName, mods.Select(mod => mod.Name).ToList()));
            }

            return string.Join(" · ", parts);
        }
        catch (Exception exception) when (exception is HttpRequestException or TaskCanceledException or JsonException)
        {
            return null;
        }
    }

    // A new mod saved from the page: the page shows it with a card of its own (the library creates its own once it reads the catalog again), and the original's name
    //  is taken now.
    private void ShowCopy(Mod copy)
    {
        CancellationToken cancellationToken = StartShowing();
        Card = new ModCard(copy, _modSearch, _shipOrCharacterNameFormatter, _categoryNamer);
        ShowMod(copy);
        ReadTakenNames(copy.Id, cancellationToken);
        ReadWhetherModDirectoryIsOnThisPc(copy.Id, cancellationToken);
    }

    // Cancels what the page still did for the mod it showed, and returns the token for the one it shows now.
    private CancellationToken StartShowing()
    {
        _showCancellation.Cancel();
        _showCancellation = new CancellationTokenSource();
        return _showCancellation.Token;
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

    // After asking; unsaved changes go with the mod.
    // Once it is deleted, the page goes back to the library.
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

        DiscoveredApi? api = _discovery.Api;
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

    // Whether the page still edits these details after something was awaited: the same mod, not discarded or saved, and no save or delete started meanwhile.
    private bool IsStillEditing(EditedModDetails details) =>
        ReferenceEquals(_details, details) && IsEditable;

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
        CheckChangedDetails();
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
        CheckChangedDetails();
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

    // The names of the mod server's other mods and its unfinished uploads, read in the background; until they arrive, a taken name is not marked.
    private void ReadTakenNames(Guid modId, CancellationToken cancellationToken)
    {
        _takenNames = [];
        TakenNamesNote = null;
        DiscoveredApi? api = _discovery.Api;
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
                IReadOnlyList<string> takenNames = await _takenNameReader.ReadForModAsync(api, modId, cancellationToken);
                MainThread.BeginInvokeOnMainThread(() => ShowTakenNames(takenNames, null, cancellationToken));
            }
            catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
            {
                // The page shows another mod now.
            }
            catch (Exception exception) when (exception is HttpRequestException or TaskCanceledException or JsonException or ModServerRefusedException)
            {
                MainThread.BeginInvokeOnMainThread(() => ShowTakenNames([], DisplayableText.ModEditing.TakenNamesFailed, cancellationToken));
            }
            catch (Exception exception)
            {
                _errorReporter.Report(exception, "Reading the names taken on the mod server");
                MainThread.BeginInvokeOnMainThread(() => ShowTakenNames([], DisplayableText.ModEditing.TakenNamesFailed, cancellationToken));
            }
        }
    }

    // The answer may have been queued just before the page moved on, so the token is checked here too.
    private void ShowTakenNames(IReadOnlyCollection<string> takenNames, string? note, CancellationToken cancellationToken)
    {
        if (cancellationToken.IsCancellationRequested)
            return;

        IEnumerable<string> normalizedNameQuery =
            from name in takenNames
            select _metadataValidator.NormalizeName(name);

        _takenNames = new HashSet<string>(normalizedNameQuery, _metadataValidator.NameComparer);
        TakenNamesNote = note;
        CheckDetails();
    }

    // Whether the mod server runs on this PC, asked in the background; the button that opens the mod's directory shows only then, and not while it is not known yet.
    private void ReadWhetherModDirectoryIsOnThisPc(Guid modId, CancellationToken cancellationToken)
    {
        IsModDirectoryOnThisPc = false;
        DiscoveredApi? api = _discovery.Api;
        if (api is null)
            return;

        Task.Run(ReadAsync);

        async Task ReadAsync()
        {
            try
            {
                ModDirectoryInfo info = await _modDirectoryClient.GetAsync(api, modId, cancellationToken);
                MainThread.BeginInvokeOnMainThread(() => SetModDirectoryOnThisPc(IsOnThisPc(info), cancellationToken));
            }
            catch (Exception exception) when (exception is OperationCanceledException or HttpRequestException or JsonException or ModServerRefusedException)
            {
                // Without an answer the button stays hidden; opening the directory is not needed to work with the mod.
            }
            catch (Exception exception)
            {
                _errorReporter.Report(exception, "Asking the mod server where a mod's directory is");
            }
        }
    }

    // The answer may have been queued just before the page moved on, so the token is checked here too.
    private void SetModDirectoryOnThisPc(bool isOnThisPc, CancellationToken cancellationToken)
    {
        if (!cancellationToken.IsCancellationRequested)
            IsModDirectoryOnThisPc = isOnThisPc;
    }

    private async Task OpenModDirectoryAsync()
    {
        DiscoveredApi? api = _discovery.Api;
        EditedModDetails? details = _details;
        if (api is null || details is null)
            return;

        string? directory = null;
        try
        {
            ModDirectoryInfo info = await _modDirectoryClient.GetAsync(api, details.Mod.Id, CancellationToken.None);
            if (IsOnThisPc(info))
                directory = info.Path;
        }
        catch (Exception exception) when (exception is HttpRequestException or TaskCanceledException or JsonException or ModServerRefusedException)
        {
            // Said in the dialog below, as a directory that is not there.
        }

        if (directory is null || !await _directoryOpener.OpenAsync(directory))
            await _dialogService.AlertAsync(DisplayableText.ModEditing.ModDirectoryNotOpenedTitle, DisplayableText.ModEditing.ModDirectoryNotOpened, DisplayableText.Common.Ok);
    }

    // The mod server reports its machine's name; a path on another machine means nothing here, also when it looks like one on this PC.
    private static bool IsOnThisPc(ModDirectoryInfo info) =>
        string.Equals(info.MachineName, Environment.MachineName, StringComparison.OrdinalIgnoreCase);

    // The size of the file on this PC that gives a file its new content; null when there is none, or it was moved or cannot be read.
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

    private static List<string> SplitAuthors(string authors)
    {
        IEnumerable<string> query =
            from author in authors.Split(',')
            let trimmedAuthor = author.Trim()
            where trimmedAuthor.Length > 0
            select trimmedAuthor;

        return query.ToList();
    }
}
