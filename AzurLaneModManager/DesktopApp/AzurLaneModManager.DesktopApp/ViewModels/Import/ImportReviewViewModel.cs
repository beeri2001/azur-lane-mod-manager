using System.Collections.ObjectModel;
using System.Text.Json;
using System.Windows.Input;
using AzurLaneModManager.ApiContract.LibraryStorage;
using AzurLaneModManager.ApiSearch.Discovery;
using AzurLaneModManager.DesktopApp.ApiIntegration.Clients;
using AzurLaneModManager.DesktopApp.ApiIntegration.Discovery;
using AzurLaneModManager.DesktopApp.ApiIntegration.FetchableResources;
using AzurLaneModManager.DesktopApp.ApiIntegration.Storage;
using AzurLaneModManager.DesktopApp.GameFileImport;
using AzurLaneModManager.DesktopApp.ModUpload;
using AzurLaneModManager.DesktopApp.Services;
using AzurLaneModManager.DisplayedTexts;
using AzurLaneModManager.Events;
using AzurLaneModManager.FetchableResources;
using AzurLaneModManager.Importing.Models.Planning;
using AzurLaneModManager.Importing.Models.Reviewing;
using AzurLaneModManager.Importing.Planning;
using AzurLaneModManager.Importing.Reviewing;
using AzurLaneModManager.Mods.Classification;
using AzurLaneModManager.Mvvm;
using AzurLaneModManager.ShipsAndCharacters;
using AzurLaneModManager.Ui;
using AzurLaneModManager.Ui.Services;
using AzurLaneModManager.Ui.Theme;
using AzurLaneModManager.Ui.ViewModels;
using AzurLaneModManager.Updates;

namespace AzurLaneModManager.DesktopApp.ViewModels.Import;

/// <summary>
/// The review of an import: the mods the importer proposes for the chosen directory or file, each checked by the rules of the review
///  (<see cref="ImportReviewValidator"/>) again after every edit, with how many are ready, need a look or cannot be uploaded yet.
/// The names already taken on the mod server and the previews' small pictures are read in the background once the review shows.
/// </summary>
public sealed class ImportReviewViewModel : ViewModelBase
{
    // What the importer left out, the kinds that need the user's look most first.
    private static readonly ImportIssueKind[] LeftOutKindOrder = [ImportIssueKind.Invalid, ImportIssueKind.NotRecognized, ImportIssueKind.Ignored];

    private static readonly IReadOnlyDictionary<ImportIssueKind, string> LeftOutKindNames = new Dictionary<ImportIssueKind, string>
    {
        [ImportIssueKind.Invalid] = DisplayableText.Import.LeftOutInvalid,
        [ImportIssueKind.NotRecognized] = DisplayableText.Import.LeftOutNotRecognized,
        [ImportIssueKind.Ignored] = DisplayableText.Import.LeftOutIgnored
    };

    private static readonly IReadOnlyDictionary<ImportIssueKind, string> LeftOutKindHints = new Dictionary<ImportIssueKind, string>
    {
        [ImportIssueKind.Invalid] = DisplayableText.Import.LeftOutInvalidHint,
        [ImportIssueKind.NotRecognized] = DisplayableText.Import.LeftOutNotRecognizedHint,
        [ImportIssueKind.Ignored] = DisplayableText.Import.LeftOutIgnoredHint
    };

    private static readonly IReadOnlyDictionary<ImportIssueKind, Color> LeftOutKindColors = new Dictionary<ImportIssueKind, Color>
    {
        [ImportIssueKind.Invalid] = AppColors.StatusProblem,
        [ImportIssueKind.NotRecognized] = AppColors.StatusWarning,
        [ImportIssueKind.Ignored] = AppColors.StatusNotInstalled
    };

    // The detail is the fact the reason names (a directory's name or path); the planner gives it for those reasons.
    private static readonly IReadOnlyDictionary<ImportIssueReason, Func<string?, string>> LeftOutReasons = new Dictionary<ImportIssueReason, Func<string?, string>>
    {
        [ImportIssueReason.Note] = _ => DisplayableText.Import.LeftOutNote,
        [ImportIssueReason.Archive] = _ => DisplayableText.Import.LeftOutArchive,
        [ImportIssueReason.UnknownFileKind] = _ => DisplayableText.Import.LeftOutUnknownFileKind,
        [ImportIssueReason.NonPrimaryPreview] = _ => DisplayableText.Import.LeftOutNonPrimaryPreview,
        [ImportIssueReason.ImageInGameDirectory] = _ => DisplayableText.Import.LeftOutImageInGameDirectory,
        [ImportIssueReason.EmptyDirectory] = _ => DisplayableText.Import.LeftOutEmptyDirectory,
        [ImportIssueReason.NoBundles] = _ => DisplayableText.Import.LeftOutNoBundles,
        [ImportIssueReason.NotInMetadataFile] = _ => DisplayableText.Import.LeftOutNotInMetadataFile,
        [ImportIssueReason.UnusedInMetadataFile] = _ => DisplayableText.Import.LeftOutUnusedInMetadataFile,
        [ImportIssueReason.MetadataFileUnreadable] = _ => DisplayableText.Import.LeftOutMetadataFileUnreadable,
        [ImportIssueReason.MetadataFileVersionUnknown] = _ => DisplayableText.Import.LeftOutMetadataFileVersionUnknown,
        [ImportIssueReason.MetadataFileInvalid] = DisplayableText.Import.LeftOutMetadataFileInvalid,
        [ImportIssueReason.MetadataFileFilesMissing] = _ => DisplayableText.Import.LeftOutMetadataFileFilesMissing,
        [ImportIssueReason.NotUnityBundle] = _ => DisplayableText.Import.LeftOutNotUnityBundle,
        [ImportIssueReason.DamagedBundle] = _ => DisplayableText.Import.LeftOutDamagedBundle,
        [ImportIssueReason.UnreadableFile] = _ => DisplayableText.Import.LeftOutUnreadableFile,
        [ImportIssueReason.SameGamePath] = detail => DisplayableText.Import.LeftOutSameGamePath(detail ?? string.Empty),
        [ImportIssueReason.PreviewWithoutMod] = _ => DisplayableText.Import.LeftOutPreviewWithoutMod,
        [ImportIssueReason.UnsupportedKind] = detail => DisplayableText.Import.LeftOutUnsupportedKind(detail ?? string.Empty)
    };

    private readonly INavigationService _navigationService;
    private readonly ImportReviewValidator _validator;
    private readonly ReviewedModFilter _modFilter;
    private readonly ImportPlanner _importPlanner;
    private readonly ReimportScope _reimportScope;
    private readonly LeftOutFileFinder _leftOutFileFinder;
    private readonly DirectoryOpener _directoryOpener;
    private readonly IDialogService _dialogService;
    private readonly ReviewPictureCreator _pictureCreator;
    private readonly TakenNameReader _takenNameReader;
    private readonly DesktopApiDiscovery _discovery;
    private readonly ModUploadService _modUploadService;
    private readonly GameFileImportService _gameFileImportService;
    private readonly FailedUploadService _failedUploadService;
    private readonly ShipAndCharacterService _shipAndCharacterService;
    private readonly FetchableResourceVersionService _fetchableResourceVersionService;
    private readonly OutdatedResourceRefresher _outdatedResourceRefresher;
    private readonly ModShipOrCharacterChooser _shipOrCharacterChooser;
    private readonly ShipOrCharacterNameFormatter _shipOrCharacterNameFormatter;
    private readonly ModCategoryNamer _categoryNamer;
    private readonly UpdateCheckService _updateCheckService;
    private readonly UploadSizeReader _uploadSizeReader;
    private readonly LibraryStorageClient _libraryStorageClient;
    private readonly DiskSpaceRules _diskSpaceRules;
    private readonly IErrorReporter _errorReporter;
    // What uploading each mod sends, read once per mod and per choice of keeping its unused files.
    private readonly Dictionary<(ProposedMod Mod, bool KeepsUnusedFiles), long> _uploadSizes = [];
    // The space on the mod server's disk as last read, or null before the first read or when it could not be read.
    private DiskSpaceInfo? _diskSpace;
    private int _readyCount;
    private string _uploadSpaceText = string.Empty;
    private bool _isUploadSpaceShort;
    // The mod server found last while the review shows, or null when there was none yet: the upload goes there.
    private DiscoveredApi? _api;
    // Whether the review's mods are on their way, so a second click does not send them again.
    private bool _isUploadStarted;
    // Whether the ready mods are being uploaded while the review stays open with the others; they can be imported once that upload ended.
    private bool _isUploadingOthers;

    // Mods that were not sent would be lost with the review, changed or not.
    private bool IsLostWhenLeft => _mods.Count > 0 && !_isUploadStarted;

    private IReadOnlyCollection<string> _takenNames = [];
    // One per shown review, cancelled when the next is shown or the review is left: what is still read for it stops, and answers that arrive afterwards are dropped.
    // A cancelled one is not disposed, since work that was given its token may still hold it.
    private CancellationTokenSource _reviewCancellation = new CancellationTokenSource();
    private string? _creatingPreviewsText;
    private string? _reimportingText;
    // What the importer put in no proposed mod, kept to replace a directory's part of it when that is imported again.
    private IReadOnlyList<ImportIssue> _leftOutIssues = [];
    // While several mods change at once, they are checked once at the end instead of after each.
    private bool _isChangingSeveral;
    private string _source = string.Empty;
    // What the paths of what was left out are shown within; null shows them in full.
    private string? _leftOutRootPath;
    private string _summary = string.Empty;
    // Every mod of the review; the list shows those that pass the chips and the search (_shownMods).
    private IReadOnlyList<ReviewedModItem> _mods = [];
    private readonly FilteredItems<ReviewedModItem> _shownMods = new FilteredItems<ReviewedModItem>();
    private readonly HashSet<ModReviewState> _shownStates = [];
    private string _searchText = string.Empty;
    private string _resultSummary = string.Empty;
    private string _emptyText = string.Empty;
    private ReviewedModItem? _selectedMod;
    private ImageSource? _largePreview;
    private bool _isLargePreviewShown;
    private IReadOnlyList<LeftOutGroup> _leftOutGroups = [];
    private bool _isLeftOutShown;
    private string _readyText = string.Empty;
    private string _toCheckText = string.Empty;
    private string _invalidText = string.Empty;
    private string _excludedText = string.Empty;
    private string _uploadSummary = string.Empty;
    private string _uploadText = string.Empty;
    private bool _canUpload;
    private bool _canMarkAllChecked;
    private bool _hasModsToCheck;
    private string? _takenNamesNote;

    /// <summary>
    /// Where the mods were read from: the chosen directory or file, several of them as the directory that holds them all and how many there were, or what takes their
    ///  place for mods reviewed again.
    /// </summary>
    public string Source
    {
        get => _source;
        private set => SetProperty(ref _source, value);
    }

    /// <summary>
    /// "14 mods found · 6 left out".
    /// </summary>
    public string Summary
    {
        get => _summary;
        private set => SetProperty(ref _summary, value);
    }

    /// <summary>
    /// The mods the chips and the search let through.
    /// Only what the list shows: a hidden mod is still imported.
    /// </summary>
    public ObservableCollection<ReviewedModItem> ShownMods => _shownMods.Items;

    /// <summary>
    /// What the search looks for, in every text a mod has.
    /// </summary>
    public string SearchText
    {
        get => _searchText;
        set
        {
            if (SetProperty(ref _searchText, value ?? string.Empty))
                ApplyFiltersAndKeepSelectionShown();
        }
    }

    /// <summary>
    /// "3 of 5 mods", or "5 mods" when all show.
    /// </summary>
    public string ResultSummary
    {
        get => _resultSummary;
        private set => SetProperty(ref _resultSummary, value);
    }

    /// <summary>
    /// Why the list is empty: no mods were found, or none match.
    /// </summary>
    public string EmptyText
    {
        get => _emptyText;
        private set => SetProperty(ref _emptyText, value);
    }

    public bool IsReadyShown => _shownStates.Contains(ModReviewState.Ready);

    public bool IsToCheckShown => _shownStates.Contains(ModReviewState.ToCheck);

    public bool IsInvalidShown => _shownStates.Contains(ModReviewState.Invalid);

    public bool IsExcludedShown => _shownStates.Contains(ModReviewState.Excluded);

    /// <summary>
    /// The mod whose details show, or null when there are none.
    /// </summary>
    public ReviewedModItem? SelectedMod
    {
        get => _selectedMod;
        private set
        {
            if (_selectedMod is not null)
                _selectedMod.IsSelected = false;

            if (SetProperty(ref _selectedMod, value))
            {
                OnPropertyChanged(nameof(HasSelectedMod));
                OnPropertyChanged(nameof(IsNothingShown));
            }

            if (_selectedMod is not null)
                _selectedMod.IsSelected = true;
        }
    }

    public bool HasSelectedMod => _selectedMod is not null;

    /// <summary>
    /// The whole preview last shown large over the page, read from its file; kept once it is closed, so it fades out with the popup.
    /// </summary>
    public ImageSource? LargePreview
    {
        get => _largePreview;
        private set => SetProperty(ref _largePreview, value);
    }

    /// <summary>
    /// Whether <see cref="LargePreview"/> shows over the page.
    /// </summary>
    public bool IsLargePreviewShown
    {
        get => _isLargePreviewShown;
        private set => SetProperty(ref _isLargePreviewShown, value);
    }

    /// <summary>
    /// Whether the details show neither a mod nor what the importer left out.
    /// </summary>
    public bool IsNothingShown => _selectedMod is null && !_isLeftOutShown;

    /// <summary>
    /// What the importer put in no proposed mod, by kind; empty when it left nothing out.
    /// </summary>
    public IReadOnlyList<LeftOutGroup> LeftOutGroups
    {
        get => _leftOutGroups;
        private set
        {
            if (SetProperty(ref _leftOutGroups, value))
            {
                OnPropertyChanged(nameof(HasLeftOut));
                OnPropertyChanged(nameof(LeftOutCountText));
                OnPropertyChanged(nameof(LeftOutColor));
            }
        }
    }

    public bool HasLeftOut => _leftOutGroups.Count > 0;

    /// <summary>
    /// "5 files and directories".
    /// </summary>
    public string LeftOutCountText => DisplayableText.Import.LeftOutCount(_leftOutGroups.Sum(group => group.Items.Count));

    /// <summary>
    /// The colour of the kind that needs the user's look most.
    /// </summary>
    public Color LeftOutColor => _leftOutGroups.Count > 0 ? _leftOutGroups[0].Color : Colors.Transparent;

    /// <summary>
    /// Whether the details show what the importer left out, instead of a mod.
    /// </summary>
    public bool IsLeftOutShown
    {
        get => _isLeftOutShown;
        private set
        {
            if (SetProperty(ref _isLeftOutShown, value))
            {
                OnPropertyChanged(nameof(IsNothingShown));
                OnPropertyChanged(nameof(LeftOutTint));
            }
        }
    }

    public Color LeftOutTint => _isLeftOutShown ? AppColors.AccentAction.WithAlpha(AppColors.SelectionTintAlpha) : Colors.Transparent;

    public string ReadyText
    {
        get => _readyText;
        private set => SetProperty(ref _readyText, value);
    }

    public string ToCheckText
    {
        get => _toCheckText;
        private set => SetProperty(ref _toCheckText, value);
    }

    public string InvalidText
    {
        get => _invalidText;
        private set => SetProperty(ref _invalidText, value);
    }

    public string ExcludedText
    {
        get => _excludedText;
        private set => SetProperty(ref _excludedText, value);
    }

    /// <summary>
    /// "11 of 14 mods will be uploaded · 2 need a look · 1 cannot be uploaded yet".
    /// </summary>
    public string UploadSummary
    {
        get => _uploadSummary;
        private set => SetProperty(ref _uploadSummary, value);
    }

    /// <summary>
    /// "Import 11 mods".
    /// </summary>
    public string UploadText
    {
        get => _uploadText;
        private set => SetProperty(ref _uploadText, value);
    }

    /// <summary>
    /// The storage space the ready mods need on the mod server and its disk's free space: "Requires 3.4 GB · 120 GB free on mod server", or that they do not fit.
    /// </summary>
    public string UploadSpaceText
    {
        get => _uploadSpaceText;
        private set => SetProperty(ref _uploadSpaceText, value);
    }

    /// <summary>
    /// Whether the ready mods do not fit on the mod server's disk with the space kept free (<see cref="DiskSpaceRules.HasRoomFor"/>), which stops the upload.
    /// </summary>
    public bool IsUploadSpaceShort
    {
        get => _isUploadSpaceShort;
        private set => SetProperty(ref _isUploadSpaceShort, value);
    }

    /// <summary>
    /// Read the space on the mod server's disk again, every few seconds while the review shows.
    /// </summary>
    public ICommand ReadDiskSpaceCommand { get; }

    /// <summary>
    /// Whether some mods are ready and fit on the mod server's disk, the review was shown while connected to the mod server, and the upload has not started yet.
    /// </summary>
    public bool CanUpload
    {
        get => _canUpload;
        private set => SetProperty(ref _canUpload, value);
    }

    /// <summary>
    /// Whether some imported mods split from a dump are not checked yet.
    /// </summary>
    public bool CanMarkAllChecked
    {
        get => _canMarkAllChecked;
        private set => SetProperty(ref _canMarkAllChecked, value);
    }

    /// <summary>
    /// Whether one or more mods are in the <see cref="ModReviewState.ToCheck"/> state: the upload leaves them behind.
    /// </summary>
    public bool HasModsToCheck
    {
        get => _hasModsToCheck;
        private set => SetProperty(ref _hasModsToCheck, value);
    }

    /// <summary>
    /// Why the names taken on the mod server are not checked (not connected, or they could not be read), or null.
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
    /// Whether the mod server can no longer read the ship list (<see cref="UpdateStatus.IsShipOrCharacterListTooNew"/>), so mods of newer skins are not recognized.
    /// </summary>
    public bool IsShipOrCharacterListTooNew => _updateCheckService.Status.IsShipOrCharacterListTooNew;

    /// <summary>
    /// How far the previews created from the bundles are ("Extracting previews: 3 of 10"), while they are created; null otherwise.
    /// </summary>
    public string? CreatingPreviewsText
    {
        get => _creatingPreviewsText;
        private set
        {
            if (SetProperty(ref _creatingPreviewsText, value))
                OnPropertyChanged(nameof(IsCreatingPreviews));
        }
    }

    public bool IsCreatingPreviews => _creatingPreviewsText is not null;

    /// <summary>
    /// Which directory is being read again ("Reading C:\Mods\Belfast…"); null otherwise.
    /// </summary>
    public string? ReimportingText
    {
        get => _reimportingText;
        private set
        {
            if (SetProperty(ref _reimportingText, value))
                OnPropertyChanged(nameof(IsReimporting));
        }
    }

    public bool IsReimporting => _reimportingText is not null;

    /// <summary>
    /// Show the details of the mod it is given.
    /// </summary>
    public ICommand SelectModCommand { get; }

    /// <summary>
    /// Show what the importer left out, instead of a mod.
    /// </summary>
    public ICommand ShowLeftOutCommand { get; }

    /// <summary>
    /// Show or hide the mods in the state it is given.
    /// </summary>
    public ICommand ToggleStateCommand { get; }

    /// <summary>
    /// Open the chosen mod's source directory in Explorer.
    /// </summary>
    public ICommand OpenSourceDirectoryCommand { get; }

    /// <summary>
    /// Read the chosen mod's directory again and, once the user has seen which mods that removes and adds, put the new mods in the place of every mod from it.
    /// </summary>
    public ICommand ReimportCommand { get; }

    /// <summary>
    /// Tick every imported mod split from a dump as checked.
    /// </summary>
    public ICommand MarkAllCheckedCommand { get; }

    /// <summary>
    /// Upload the mods that are ready, in the background, and go back to the import's start; the progress window shows how far it is, and the start says how it ended.
    /// </summary>
    public ICommand UploadCommand { get; }

    /// <summary>
    /// Back to the import's start, uploading nothing; the previews created in the review go.
    /// </summary>
    public ICommand CancelCommand { get; }

    /// <summary>
    /// Create the small pictures of the review's previews in the background, as large as it is given (in pixels), once per review: when the page shows, which knows how
    ///  large it shows them.
    /// </summary>
    public ICommand CreateThumbnailsCommand { get; }

    /// <summary>
    /// Shows the selected mod's whole preview large over the page (<see cref="LargePreview"/>).
    /// </summary>
    public ICommand ShowLargePreviewCommand { get; }

    public ICommand CloseLargePreviewCommand { get; }

    /// <summary>
    /// Read the ships again when the mod server has another version of them, for when a ship is about to be chosen; the mods show them once read.
    /// </summary>
    public ICommand CheckShipAndCharacterListsCommand { get; }

    /// <summary>
    /// See <see cref="Navigation.ILeaveConfirmation.UnsavedChanges"/>: the review itself, also when the user changed nothing in it.
    /// </summary>
    public string? UnsavedChanges => IsLostWhenLeft ? DisplayableText.Close.ReviewLost : null;

    public ImportReviewViewModel(
        INavigationService navigationService,
        ImportReviewValidator validator,
        ReviewedModFilter modFilter,
        ImportPlanner importPlanner,
        ReimportScope reimportScope,
        LeftOutFileFinder leftOutFileFinder,
        DirectoryOpener directoryOpener,
        IDialogService dialogService,
        ReviewPictureCreator pictureCreator,
        TakenNameReader takenNameReader,
        DesktopApiDiscovery discovery,
        ModUploadService modUploadService,
        GameFileImportService gameFileImportService,
        FailedUploadService failedUploadService,
        ShipAndCharacterService shipAndCharacterService,
        FetchableResourceVersionService fetchableResourceVersionService,
        OutdatedResourceRefresher outdatedResourceRefresher,
        ModShipOrCharacterChooser shipOrCharacterChooser,
        ShipOrCharacterNameFormatter shipOrCharacterNameFormatter,
        ModCategoryNamer categoryNamer,
        UpdateCheckService updateCheckService,
        UploadSizeReader uploadSizeReader,
        LibraryStorageClient libraryStorageClient,
        DiskSpaceRules diskSpaceRules,
        IEventBus eventBus,
        IErrorReporter errorReporter,
        ICommandFailureHandler commandFailureHandler)
        : base(errorReporter, commandFailureHandler)
    {
        _navigationService = navigationService;
        _validator = validator;
        _modFilter = modFilter;
        _importPlanner = importPlanner;
        _reimportScope = reimportScope;
        _leftOutFileFinder = leftOutFileFinder;
        _directoryOpener = directoryOpener;
        _dialogService = dialogService;
        _pictureCreator = pictureCreator;
        _takenNameReader = takenNameReader;
        _discovery = discovery;
        _modUploadService = modUploadService;
        _gameFileImportService = gameFileImportService;
        _failedUploadService = failedUploadService;
        _shipAndCharacterService = shipAndCharacterService;
        _fetchableResourceVersionService = fetchableResourceVersionService;
        _outdatedResourceRefresher = outdatedResourceRefresher;
        _shipOrCharacterChooser = shipOrCharacterChooser;
        _shipOrCharacterNameFormatter = shipOrCharacterNameFormatter;
        _categoryNamer = categoryNamer;
        _updateCheckService = updateCheckService;
        _uploadSizeReader = uploadSizeReader;
        _libraryStorageClient = libraryStorageClient;
        _diskSpaceRules = diskSpaceRules;
        _errorReporter = errorReporter;

        SelectModCommand = CreateCommand<ReviewedModItem>(DisplayableText.Actions.ImportReview.ShowProposedMod, SelectMod);
        ShowLeftOutCommand = CreateCommand(DisplayableText.Actions.ImportReview.ShowLeftOut, ShowLeftOut);
        ToggleStateCommand = CreateCommand<ModReviewState>(DisplayableText.Actions.ImportReview.FilterProposedMods, ToggleState);
        OpenSourceDirectoryCommand = CreateAsyncCommand(DisplayableText.Actions.ImportReview.OpenSourceDirectory, OpenSourceDirectoryAsync);
        ReimportCommand = CreateAsyncCommand(DisplayableText.Actions.ImportReview.ImportDirectoryAgain, ReimportAsync);
        MarkAllCheckedCommand = CreateCommand(DisplayableText.Actions.ImportReview.MarkToCheckAsChecked, MarkAllChecked);
        UploadCommand = CreateAsyncCommand(DisplayableText.Actions.ImportReview.Upload, UploadAsync);
        CancelCommand = CreateAsyncCommand(DisplayableText.Actions.ImportReview.Leave, CancelAsync);
        CreateThumbnailsCommand = CreateCommand<uint>(DisplayableText.Actions.ImportReview.CreateThumbnails, _pictureCreator.StartThumbnails);
        ShowLargePreviewCommand = CreateCommand(DisplayableText.Actions.ImportReview.ShowLargePreview, ShowLargePreview);
        CloseLargePreviewCommand = CreateCommand(DisplayableText.Actions.ImportReview.CloseLargePreview, () => IsLargePreviewShown = false);
        ReadDiskSpaceCommand = CreateAsyncCommand(DisplayableText.Actions.ImportReview.ReadDiskSpace, ReadDiskSpaceAsync);
        CheckShipAndCharacterListsCommand = CreateAsyncCommand(DisplayableText.Actions.ModDetails.CheckShipAndCharacterLists, _fetchableResourceVersionService.CheckAsync);

        // The view model lives as long as the app, so the subscriptions are never removed.
        eventBus.Subscribe<ApiDiscoveryStateChanged>(OnApiDiscoveryStateChanged, EventDelivery.OnMainThread);
        eventBus.Subscribe<ShipsAndCharactersChanged>(OnShipsAndCharactersChanged, EventDelivery.OnMainThread);
        eventBus.Subscribe<UpdateStatusChanged>(_ => OnPropertyChanged(nameof(IsShipOrCharacterListTooNew)), EventDelivery.OnMainThread);
        _pictureCreator.PreviewProgressChanged += OnPreviewProgressChanged;
    }

    /// <summary>
    /// Fill the review with the <paramref name="plan"/> the importer created for what <paramref name="source"/> names, before it is shown.
    /// Each proposed mod gets one reviewed mod for as long as the review shows: its edits go into the proposal's draft.
    /// </summary>
    /// <param name="source">See <see cref="Source"/>.</param>
    /// <param name="leftOutRootPath">The chosen directory or file, or the directory that holds all chosen ones, which the paths of what was left out are shown within;
    ///  null shows them in full.</param>
    /// <param name="plan">The importer's plan.</param>
    public void Show(string source, string? leftOutRootPath, ImportPlan plan)
    {
        MainThreadGuard.ThrowIfNotOnMainThread();

        ShowMods(source, leftOutRootPath, CreateItems(plan), _leftOutFileFinder.FindLeftOutIssues(plan));
    }

    /// <summary>
    /// Fill the review with <paramref name="mods"/> that were reviewed before, with their edits and why their last upload failed, before it is shown: the mods that
    ///  were not uploaded, checked again.
    /// <paramref name="title"/> takes the place of the path they were read from; nothing was left out by an importer this time.
    /// </summary>
    public void ShowAgain(string title, IReadOnlyList<(ReviewedMod Mod, string LastFailure)> mods)
    {
        MainThreadGuard.ThrowIfNotOnMainThread();

        IEnumerable<ReviewedMod> reviewedQuery =
            from mod in mods
            select mod.Mod;

        IEnumerable<string> lastFailureQuery =
            from mod in mods
            select mod.LastFailure;

        List<ReviewedModItem> items = CreateItems(reviewedQuery.ToList(), [], lastFailureQuery.ToList());

        ShowMods(title, null, items, []);
    }

    /// <summary>
    /// Whether the review may be left: true when nothing of it would be lost, or the user chooses to leave it.
    /// What is still done for it stops then.
    /// </summary>
    public async Task<bool> ConfirmLeaveAsync()
    {
        if (IsLostWhenLeft)
        {
            bool discards = await _dialogService.ConfirmAsync(
                DisplayableText.Import.LeaveTitle,
                DisplayableText.Import.LeaveMessage,
                DisplayableText.Import.LeaveDiscard,
                DisplayableText.Import.LeaveKeepReviewing);
            if (!discards)
                return false;
        }

        CancelReviewWork();
        _pictureCreator.Leave(_isUploadStarted);
        if (!_isUploadStarted)
            CancelReviewOfGameFiles(_leftOutRootPath);

        return true;
    }

    // Shown as the library shows its mods: by name, ignoring letter case.
    // A rename does not move a mod.
    private List<ReviewedModItem> CreateItems(ImportPlan plan)
    {
        IEnumerable<ReviewedMod> reviewedQuery =
            from proposedMod in plan.Mods
            select new ReviewedMod(proposedMod);

        IEnumerable<ReviewedMod> reviewedByNameQuery = reviewedQuery.OrderBy(reviewedMod => reviewedMod.Draft.Name, StringComparer.InvariantCultureIgnoreCase);

        List<ReviewedMod> reviewedMods = reviewedByNameQuery.ToList();

        return CreateItems(reviewedMods, plan.Issues, new string?[reviewedMods.Count]);
    }

    // The mods with what the importer did not install of them, each with the reason the importer gave (issues, none for mods reviewed again), and why their last
    //  upload failed (lastFailures, in their order, null when none did).
    private List<ReviewedModItem> CreateItems(
        IReadOnlyList<ReviewedMod> mods,
        IReadOnlyList<ImportIssue> issues,
        IReadOnlyList<string?> lastFailures)
    {
        IReadOnlyList<ModLeftOutFiles> modFiles = _leftOutFileFinder.FindForMods(mods, issues);

        List<ReviewedModItem> items = [];
        for (int index = 0; index < mods.Count; index++)
            items.Add(CreateItem(mods[index], modFiles[index], lastFailures[index]));

        return items;
    }

    private void ShowMods(string source, string? leftOutRootPath, IReadOnlyList<ReviewedModItem> mods, IReadOnlyList<ImportIssue> leftOutIssues)
    {
        CancelReviewWork();
        _pictureCreator.Start(mods, _isUploadStarted);
        ShowPreviewProgress();

        foreach (ReviewedModItem mod in _mods)
            mod.Changed -= OnModChanged;

        foreach (ReviewedModItem mod in mods)
            mod.Changed += OnModChanged;

        // A review of the files from Android that another review takes the place of, before it was cancelled or uploaded, is cancelled.
        if (!_isUploadStarted && !string.Equals(_leftOutRootPath, leftOutRootPath, StringComparison.OrdinalIgnoreCase))
            CancelReviewOfGameFiles(_leftOutRootPath);

        Source = source;
        _leftOutRootPath = leftOutRootPath;
        _mods = mods;
        ShowEveryState();
        _searchText = string.Empty;
        OnPropertyChanged(nameof(SearchText));
        ShowLeftOutIssues(leftOutIssues);
        // With no mods proposed, what was left out is all there is to see.
        if (mods.Count == 0 && HasLeftOut)
            ShowLeftOut();
        else
            SelectMod(mods.FirstOrDefault());
        _takenNames = [];
        _isUploadStarted = false;
        _isUploadingOthers = false;
        TakenNamesNote = null;

        DiscoveredApi? api = _discovery.Api;
        _api = api;
        _diskSpace = null;
        _uploadSizes.Clear();
        CheckMods();
        if (api is null)
            TakenNamesNote = DisplayableText.Import.NotConnected;
        else
            StartReadingTakenNames(api);
    }

    // A mod server found while the review shows takes the place of the one before (or of none): its names and its disk's space count from now on.
    // One that is lost stays, as the upload says then that it failed; so does the one an upload went to.
    // One that became another version is no longer used: it still answers, so an upload to it would not fail.
    private async Task OnApiDiscoveryStateChanged(ApiDiscoveryStateChanged discoveryChange)
    {
        if (_mods.Count == 0 || _isUploadStarted)
            return;

        if (discoveryChange.State == ApiDiscoveryState.OtherVersion)
        {
            _api = null;
            _diskSpace = null;
            TakenNamesNote = DisplayableText.Import.VersionMismatch;
            CheckMods();
            return;
        }

        if (discoveryChange.Api is not DiscoveredApi api)
            return;

        _api = api;
        _diskSpace = null;
        TakenNamesNote = null;
        CheckMods();
        StartReadingTakenNames(api);
        await ReadDiskSpaceAsync();
    }

    private void StartReadingTakenNames(DiscoveredApi api)
    {
        CancellationToken cancellationToken = _reviewCancellation.Token;
        HashSet<Guid> proposedModIds = ProposedModIdsOf(_mods);
        Task.Run(() => ReadTakenNamesAsync(api, proposedModIds, cancellationToken));
    }

    // Stops what is still done for the shown review; the next one gets a new token.
    private void CancelReviewWork()
    {
        _reviewCancellation.Cancel();
        _reviewCancellation = new CancellationTokenSource();
    }

    // Nothing is uploaded while previews are still being created; once the last is, the review may be.
    private void OnPreviewProgressChanged(object? sender, EventArgs eventArgs)
    {
        ShowPreviewProgress();
        if (!_pictureCreator.IsCreatingPreviews)
            CheckMods();
    }

    private void ShowPreviewProgress() =>
        CreatingPreviewsText = _pictureCreator.IsCreatingPreviews
            ? DisplayableText.Import.ExtractingPreviews(
                _pictureCreator.CreatedPreviewCount,
                _pictureCreator.PreviewsToCreateCount)
            : null;

    private void ShowLeftOutIssues(IReadOnlyList<ImportIssue> issues)
    {
        IEnumerable<ImportIssue> byPathQuery = issues.OrderBy(issue => issue.Path, StringComparer.InvariantCultureIgnoreCase);

        _leftOutIssues = byPathQuery.ToList();
        LeftOutGroups = CreateLeftOutGroups(_leftOutRootPath, _leftOutIssues);
        Summary = DisplayableText.Import.Found(_mods.Count, _leftOutIssues.Count);
    }

    private async Task OpenSourceDirectoryAsync()
    {
        if (_selectedMod is not null && !await _directoryOpener.OpenAsync(_selectedMod.SourcePath))
            await _dialogService.AlertAsync(DisplayableText.Import.SourceDirectoryNotOpenedTitle, DisplayableText.Import.NotFound, DisplayableText.Common.Ok);
    }

    // The directory is read first, and nothing changes until the user has seen what that removes and adds.
    // The upload waits meanwhile, and a review that was left or replaced by then is not touched.
    private async Task ReimportAsync()
    {
        string? directory = _selectedMod?.Mod.ProposedMod.ReimportDirectoryPath;
        if (directory is null || IsReimporting || _isUploadStarted)
            return;

        CancellationToken cancellationToken = _reviewCancellation.Token;
        ReimportingText = DisplayableText.Import.Reading(directory);
        CheckMods();
        try
        {
            // The plan depends on the game's ships and characters, as for the first import.
            await _outdatedResourceRefresher.RefreshAsync(cancellationToken);
            if (!_shipAndCharacterService.Index.HasShipsAndCharacters)
            {
                await _dialogService.AlertAsync(DisplayableText.Import.Reimport, DisplayableText.Import.NoShipOrCharacterList, DisplayableText.Common.Ok);
                return;
            }

            ImportPlan plan = await Task.Run(() => _importPlanner.Plan(directory, null, cancellationToken));

            if (!cancellationToken.IsCancellationRequested && await ConfirmReimportAsync(directory, plan) && !cancellationToken.IsCancellationRequested)
                ReplaceMods(directory, plan);
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            // The review was left or replaced while the directory was read.
        }
        catch (Exception exception) when (exception is DirectoryNotFoundException or FileNotFoundException)
        {
            await _dialogService.AlertAsync(DisplayableText.Import.Reimport, DisplayableText.Import.NotFound, DisplayableText.Common.Ok);
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            await _dialogService.AlertAsync(DisplayableText.Import.Reimport, DisplayableText.Import.ReadFailed(directory), DisplayableText.Common.Ok);
        }
        finally
        {
            ReimportingText = null;
            CheckMods();
        }
    }

    // The user is told every mod that goes and every mod that comes, by name, also when it is only one.
    private async Task<bool> ConfirmReimportAsync(string directory, ImportPlan plan)
    {
        IEnumerable<string> removedQuery =
            from mod in _mods
            where _reimportScope.Includes(directory, mod.SourcePath)
            select mod.Name;

        IEnumerable<string> importedQuery =
            from mod in plan.Mods
            orderby mod.ModDraft.Name
            select mod.ModDraft.Name;

        List<string> removedNames = removedQuery.ToList();
        List<string> importedNames = importedQuery.ToList();

        return await _dialogService.ConfirmAsync(DisplayableText.Import.ReimportConfirmTitle, DisplayableText.Import.ReimportConfirmation(directory, removedNames, importedNames), DisplayableText.Import.ReimportAccept, DisplayableText.Common.Cancel);
    }

    // The new mods take their place by name among the others, which stay where they are, and the first of them shows.
    private void ReplaceMods(string directory, ImportPlan plan)
    {
        List<ReviewedModItem> mods = [];
        foreach (ReviewedModItem mod in _mods)
        {
            if (_reimportScope.Includes(directory, mod.SourcePath))
                RemoveMod(mod);
            else
                mods.Add(mod);
        }

        List<ReviewedModItem> newMods = CreateItems(plan);
        foreach (ReviewedModItem newMod in newMods)
        {
            newMod.Changed += OnModChanged;
            int index = mods.FindIndex(mod => string.Compare(mod.Name, newMod.Name, StringComparison.InvariantCultureIgnoreCase) > 0);
            mods.Insert(index < 0 ? mods.Count : index, newMod);
        }

        IEnumerable<ImportIssue> keptIssueQuery =
            from issue in _leftOutIssues
            where !_reimportScope.Includes(directory, issue.Path)
            select issue;

        _mods = mods;
        ImportIssue[] leftOutIssues = [.. keptIssueQuery, .. _leftOutFileFinder.FindLeftOutIssues(plan)];
        ShowLeftOutIssues(leftOutIssues);
        _pictureCreator.Add(newMods);
        ShowPreviewProgress();
        CheckMods();

        if (newMods.Count > 0)
        {
            SelectMod(newMods[0]);
        }
        else if (mods.Count == 0 && HasLeftOut)
        {
            ShowLeftOut();
        }
        else
        {
            SelectMod(null);
            ApplyFiltersAndKeepSelectionShown();
        }
    }

    private void RemoveMod(ReviewedModItem mod)
    {
        mod.Changed -= OnModChanged;
        _pictureCreator.Remove(mod);
    }

    // New ships can name the mods' ships, which showed by id until then; the ships the importer found stay as they are.
    private void OnShipsAndCharactersChanged(ShipsAndCharactersChanged change)
    {
        foreach (ReviewedModItem mod in _mods)
            mod.ShowShipsAndCharacters();

        ApplyFilters();
    }

    private void ShowEveryState()
    {
        _shownStates.Clear();
        _shownStates.UnionWith(new ModReviewState[] { ModReviewState.Ready, ModReviewState.ToCheck, ModReviewState.Invalid, ModReviewState.Excluded });
        OnShownStatesChanged();
    }

    private void ToggleState(ModReviewState state)
    {
        if (!_shownStates.Remove(state))
            _shownStates.Add(state);

        OnShownStatesChanged();
        ApplyFiltersAndKeepSelectionShown();
    }

    private void OnShownStatesChanged()
    {
        OnPropertyChanged(nameof(IsReadyShown));
        OnPropertyChanged(nameof(IsToCheckShown));
        OnPropertyChanged(nameof(IsInvalidShown));
        OnPropertyChanged(nameof(IsExcludedShown));
    }

    // A filter the user changed moves the details along, unless they show what was left out.
    // A mod that only moved out of the list by an edit stays in the details: see ApplyFilters.
    private void ApplyFiltersAndKeepSelectionShown()
    {
        ApplyFilters();
        if (!IsLeftOutShown && (_selectedMod is null || !ShownMods.Contains(_selectedMod)))
            SelectMod(ShownMods.FirstOrDefault());
    }

    // Also after every check, as an edit can change a mod's state; the details stay on an edited mod that leaves the list, so it can be edited on and its tick taken back.
    private void ApplyFilters()
    {
        string searchQuery = _searchText.Trim();

        IEnumerable<ReviewedModItem> query =
            from mod in _mods
            where _modFilter.IsShown(mod.Mod, mod.State, _shownStates, searchQuery)
            select mod;

        List<ReviewedModItem> matches = query.ToList();

        _shownMods.Show(matches);

        ResultSummary = matches.Count == _mods.Count ? DisplayableText.ModList.ModCount(_mods.Count) : DisplayableText.ModList.MatchCount(matches.Count, _mods.Count);
        EmptyText = _mods.Count == 0 ? DisplayableText.Import.NoMods : DisplayableText.ModList.NoMatches;
    }

    private async Task CancelAsync()
    {
        if (await ConfirmLeaveAsync())
            await _navigationService.PopAsync();
    }

    // A review of the files from Android was cancelled: they stay waiting on the mod server, and the copy on this PC goes once nothing needs it; any other review is
    //  not the import from Android's, which leaves it alone.
    private void CancelReviewOfGameFiles(string? rootPath) =>
        RunGameFileReviewEnd(rootPath, _gameFileImportService.CancelReviewAsync);

    // The upload of a review of the files from Android ended: they are deleted from the mod server, and the copy on this PC once nothing needs it; any other review
    //  is not the import from Android's, which leaves it alone.
    private void EndReviewOfGameFiles(DiscoveredApi api, string? rootPath) =>
        RunGameFileReviewEnd(rootPath, path => _gameFileImportService.EndReviewAsync(api, path));

    private void RunGameFileReviewEnd(string? rootPath, Func<string, Task> endAsync)
    {
        if (rootPath is null)
            return;

        Task.Run(EndInBackgroundAsync);

        async Task EndInBackgroundAsync()
        {
            try
            {
                await endAsync(rootPath);
            }
            catch (Exception exception)
            {
                _errorReporter.Report(exception, "Ending the review of the files from Android");
            }
        }
    }

    private static HashSet<Guid> ProposedModIdsOf(IReadOnlyList<ReviewedModItem> mods)
    {
        IEnumerable<Guid> query =
            from mod in mods
            select mod.Mod.ProposedMod.Id;

        return query.ToHashSet();
    }

    // Only a preview with its small picture: one Windows could not read for that shows nothing large either.
    private void ShowLargePreview()
    {
        if (_selectedMod is not { HasThumbnail: true } mod || mod.Mod.ProposedMod.PreviewImagePath is not string path)
            return;

        LargePreview = ImageSource.FromFile(path);
        IsLargePreviewShown = true;
    }

    private void SelectMod(ReviewedModItem? mod)
    {
        IsLeftOutShown = false;
        SelectedMod = mod;
    }

    private void ShowLeftOut()
    {
        SelectedMod = null;
        IsLeftOutShown = true;
    }

    // One group per kind, in the order of the issues within each.
    private static List<LeftOutGroup> CreateLeftOutGroups(string? rootPath, IReadOnlyList<ImportIssue> issues)
    {
        List<LeftOutGroup> groups = [];
        foreach (ImportIssueKind kind in LeftOutKindOrder)
        {
            IEnumerable<LeftOutItem> itemQuery =
                from issue in issues
                where issue.Kind == kind
                select CreateLeftOutItem(rootPath, issue);

            List<LeftOutItem> items = itemQuery.ToList();
            if (items.Count > 0)
                groups.Add(new LeftOutGroup(DisplayableText.Import.LeftOutGroupTitle(LeftOutKindNames[kind], items.Count), LeftOutKindHints[kind], LeftOutKindColors[kind], items));
        }

        return groups;
    }

    private ReviewedModItem CreateItem(ReviewedMod mod, ModLeftOutFiles files, string? lastFailure)
    {
        string modPath = mod.ProposedMod.SourcePath;

        IEnumerable<LeftOutItem> unusedQuery =
            from file in files.UnusedFiles
            select new LeftOutItem(file.Path, DescribeReason(file.Issue));

        IEnumerable<LeftOutItem> leftOutQuery =
            from file in files.LeftOutFiles
            select new LeftOutItem(DescribePath(modPath, file.Path), DescribeReason(file.Issue));

        List<LeftOutItem> unusedFiles = unusedQuery.ToList();
        List<LeftOutItem> leftOutFiles = leftOutQuery.ToList();

        return new ReviewedModItem(
            mod,
            unusedFiles,
            leftOutFiles,
            files.LeftOutFileKeepers,
            _shipOrCharacterChooser,
            _shipOrCharacterNameFormatter,
            _categoryNamer,
            _errorReporter,
            lastFailure);
    }

    // No issue: the file is no game file.
    private static string DescribeReason(ImportIssue? issue) =>
        issue is null ? DisplayableText.Import.LeftOutNotGameFile : LeftOutReasons[issue.Reason](issue.Detail);

    // In full without a root path.
    private static LeftOutItem CreateLeftOutItem(string? rootPath, ImportIssue issue) =>
        new LeftOutItem(rootPath is null ? issue.Path : DescribePath(rootPath, issue.Path), DescribeReason(issue));

    // Its path within rootPath; when rootPath is the file itself (an import of a single file), its name.
    private static string DescribePath(string rootPath, string path)
    {
        string relativePath = Path.GetRelativePath(rootPath, path);
        return relativePath == "." ? Path.GetFileName(path) : relativePath;
    }

    private void OnModChanged(object? sender, EventArgs eventArgs)
    {
        if (!_isChangingSeveral)
            CheckMods();
    }

    // Every mod again: a new name can clash with another mod's, or stop clashing.
    private void CheckMods()
    {
        IEnumerable<ReviewedMod> query =
            from mod in _mods
            select mod.Mod;

        List<ReviewedMod> reviewedMods = query.ToList();

        IReadOnlyList<IReadOnlyList<ModReviewProblem>> problems = _validator.Validate(reviewedMods, _takenNames);
        Dictionary<ModReviewState, int> stateCounts = [];
        for (int index = 0; index < _mods.Count; index++)
        {
            ReviewedModItem mod = _mods[index];
            IReadOnlyList<ModReviewProblem> modProblems = problems[index];
            ModReviewState state = _validator.GetState(mod.Mod, modProblems);
            mod.ShowProblems(modProblems, state);
            stateCounts[state] = stateCounts.GetValueOrDefault(state) + 1;
        }

        int readyCount = stateCounts.GetValueOrDefault(ModReviewState.Ready);
        int toCheckCount = stateCounts.GetValueOrDefault(ModReviewState.ToCheck);
        int invalidCount = stateCounts.GetValueOrDefault(ModReviewState.Invalid);
        ReadyText = DisplayableText.Import.ReadyCount(readyCount);
        ToCheckText = DisplayableText.Import.ToApproveCount(toCheckCount);
        InvalidText = DisplayableText.Import.InvalidCount(invalidCount);
        ExcludedText = DisplayableText.Import.ExcludedCount(stateCounts.GetValueOrDefault(ModReviewState.Excluded));
        UploadSummary = DisplayableText.Import.UploadSummary(readyCount, readyCount + toCheckCount + invalidCount, toCheckCount, invalidCount);
        UploadText = DisplayableText.Import.Upload(readyCount);
        _readyCount = readyCount;
        HasModsToCheck = toCheckCount > 0;
        ShowUploadSpace();
        CanMarkAllChecked = _mods.Any(IsWaitingForCheck);
        ApplyFilters();
    }

    // Only the mods that are ready go; while some are left to check or fix, the review stays open with the rest, and its button waits for the upload to end.
    // The disk's space is read once more first: it may have run out since the last read.
    private async Task UploadAsync()
    {
        DiscoveredApi? api = _api;
        if (!CanUpload || api is null)
            return;

        await ReadDiskSpaceAsync();
        if (IsUploadSpaceShort)
        {
            await _dialogService.AlertAsync(DisplayableText.Import.UploadSpaceShortTitle, UploadSpaceText, DisplayableText.Common.Ok);
            return;
        }

        if (!CanUpload)
            return;

        IEnumerable<ReviewedMod> readyModQuery =
            from mod in _mods
            where mod.State == ModReviewState.Ready
            select mod.Mod;

        List<ReviewedMod> readyMods = readyModQuery.ToList();
        bool hasModsLeft = _mods.Any(mod => mod.State is ModReviewState.ToCheck or ModReviewState.Invalid);

        CanUpload = false;
        if (hasModsLeft)
        {
            KeepOnlyModsNotReady();
            // The files from Android stay on the mod server for the mods that stay in the review.
            StartUpload(api, readyMods, null);
            return;
        }

        _isUploadStarted = true;
        StartUpload(api, readyMods, _leftOutRootPath);
        await _navigationService.PopAsync();
    }

    // The names of the mods that go are taken from now on.
    private void KeepOnlyModsNotReady()
    {
        List<ReviewedModItem> keptMods = [];
        List<string> takenNames = [.. _takenNames];
        foreach (ReviewedModItem mod in _mods)
        {
            if (mod.State != ModReviewState.Ready)
            {
                keptMods.Add(mod);
                continue;
            }

            mod.Changed -= OnModChanged;
            _pictureCreator.Release(mod);
            takenNames.Add(mod.Name.Trim());
        }

        _isUploadingOthers = true;
        _mods = keptMods;
        _takenNames = takenNames;
        CheckMods();
        SelectMod(keptMods.FirstOrDefault(mod => mod.State is ModReviewState.ToCheck or ModReviewState.Invalid));
        ApplyFiltersAndKeepSelectionShown();
    }

    // The review still open may be imported again, with the names as they are on the mod server now; an upload of an earlier review does not matter to it.
    private void ShowUploadOfOthersEnded(DiscoveredApi api, CancellationToken cancellationToken)
    {
        if (cancellationToken.IsCancellationRequested || _isUploadStarted)
            return;

        _isUploadingOthers = false;
        CheckMods();
        HashSet<Guid> proposedModIds = ProposedModIdsOf(_mods);
        Task.Run(() => ReadTakenNamesAsync(api, proposedModIds, cancellationToken));
    }

    private async Task ReadDiskSpaceAsync()
    {
        DiscoveredApi? api = _api;
        if (api is null)
            return;

        try
        {
            _diskSpace = await _libraryStorageClient.GetDiskSpaceAsync(api, CancellationToken.None);
        }
        catch (Exception exception) when (exception is HttpRequestException or TaskCanceledException or JsonException or ModServerRefusedException)
        {
            // Not known: the line only says what the mods need, and the upload is not stopped.
            _diskSpace = null;
        }

        ShowUploadSpace();
    }

    // What the ready mods need, against the disk's space as last read; a mod whose files cannot be read counts for nothing, as its upload fails on its own.
    private void ShowUploadSpace()
    {
        IEnumerable<long> sizeQuery =
            from mod in _mods
            where mod.State == ModReviewState.Ready
            select GetUploadSize(mod.Mod);

        long neededBytes = sizeQuery.Sum();
        bool fits = _diskSpace is null || _diskSpaceRules.HasRoomFor(neededBytes, _diskSpace);

        UploadSpaceText = (_readyCount, _diskSpace) switch
        {
            (0, _) => string.Empty,
            (_, { FreeBytes: long freeBytes }) when !fits => DisplayableText.Import.UploadSpaceShort(neededBytes, DiskSpaceRules.KeptFreeBytes, freeBytes),
            (_, { FreeBytes: long freeBytes }) => DisplayableText.Import.UploadSpace(neededBytes, freeBytes),
            _ => DisplayableText.Import.UploadSpaceNeeded(neededBytes)
        };
        IsUploadSpaceShort = !fits;
        CanUpload = _readyCount > 0 && fits && _api is not null && !_isUploadStarted && !_isUploadingOthers && !_pictureCreator.IsCreatingPreviews && !IsReimporting;
    }

    private long GetUploadSize(ReviewedMod mod)
    {
        (ProposedMod, bool) key = (mod.ProposedMod, mod.KeepsUnusedFiles);
        if (_uploadSizes.TryGetValue(key, out long size))
            return size;

        try
        {
            size = _uploadSizeReader.ReadSize(mod);
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            size = 0;
        }

        _uploadSizes[key] = size;
        return size;
    }

    // The upload runs on in the background while the app is used; how it ends is published (ModsUploaded).
    // Once it ended, a review of the files from Android is over (see EndReviewOfGameFiles).
    private void StartUpload(DiscoveredApi api, IReadOnlyList<ReviewedMod> mods, string? rootPath)
    {
        CancellationToken cancellationToken = _reviewCancellation.Token;
        Task.Run(UploadInBackgroundAsync);

        async Task UploadInBackgroundAsync()
        {
            try
            {
                await _modUploadService.UploadAsync(api, mods);
            }
            catch (Exception exception)
            {
                _errorReporter.Report(exception, "Uploading the reviewed mods");
            }

            EndReviewOfGameFiles(api, rootPath);
            MainThread.BeginInvokeOnMainThread(() => ShowUploadOfOthersEnded(api, cancellationToken));
        }
    }

    private void MarkAllChecked()
    {
        _isChangingSeveral = true;
        try
        {
            foreach (ReviewedModItem mod in _mods)
            {
                if (IsWaitingForCheck(mod))
                    mod.IsChecked = true;
            }
        }
        finally
        {
            _isChangingSeveral = false;
        }

        CheckMods();
    }

    // The names of the mod server's mods and of its drafts, which it refuses for a new mod; not those of the drafts the review's mods left when their upload failed,
    //  as their uploads go on with them.
    private async Task ReadTakenNamesAsync(DiscoveredApi api, HashSet<Guid> proposedModIds, CancellationToken cancellationToken)
    {
        try
        {
            IReadOnlyDictionary<Guid, Guid> leftDraftIds = await _failedUploadService.GetLeftDraftsAsync(api);

            IEnumerable<Guid> ownDraftIdQuery =
                from leftDraft in leftDraftIds
                where proposedModIds.Contains(leftDraft.Key)
                select leftDraft.Value;

            HashSet<Guid> ownDraftIds = ownDraftIdQuery.ToHashSet();
            IReadOnlyList<string> takenNames = await _takenNameReader.ReadForNewModsAsync(api, ownDraftIds, cancellationToken);
            MainThread.BeginInvokeOnMainThread(() => ShowTakenNames(api, takenNames, null, cancellationToken));
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            // The review was left or replaced.
        }
        catch (Exception exception)
            when (exception is HttpRequestException or TaskCanceledException or JsonException or ModServerRefusedException)
        {
            MainThread.BeginInvokeOnMainThread(() => ShowTakenNames(api, [], DisplayableText.Import.TakenNamesFailed, cancellationToken));
        }
        catch (Exception exception)
        {
            _errorReporter.Report(exception, "Reading the names taken on the mod server");
            MainThread.BeginInvokeOnMainThread(() => ShowTakenNames(api, [], DisplayableText.Import.TakenNamesFailed, cancellationToken));
        }
    }

    // The answer may have been queued just before the review was left, so the token is checked here too.
    // An answer of a mod server another one took the place of is dropped.
    private void ShowTakenNames(DiscoveredApi api, IReadOnlyCollection<string> takenNames, string? note, CancellationToken cancellationToken)
    {
        if (cancellationToken.IsCancellationRequested || api != _api)
            return;

        _takenNames = takenNames;
        TakenNamesNote = note;
        CheckMods();
    }

    private static bool IsWaitingForCheck(ReviewedModItem mod) =>
        mod.IsIncluded && mod.NeedsCheck && !mod.IsChecked;
}
