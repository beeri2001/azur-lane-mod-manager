using System.Collections.ObjectModel;
using System.Text.Json;
using System.Windows.Input;
using AzurLaneModManager.ApiContract.Discovery;
using AzurLaneModManager.DesktopApp.ApiIntegration.Clients;
using AzurLaneModManager.DesktopApp.ApiIntegration.Discovery;
using AzurLaneModManager.DesktopApp.ModUpload;
using AzurLaneModManager.DesktopApp.Services;
using AzurLaneModManager.DesktopApp.Storage;
using AzurLaneModManager.DisplayedTexts;
using AzurLaneModManager.Events;
using AzurLaneModManager.Importing.Models.Planning;
using AzurLaneModManager.Importing.Models.Previews;
using AzurLaneModManager.Importing.Models.Reviewing;
using AzurLaneModManager.Importing.Planning;
using AzurLaneModManager.Importing.Previews;
using AzurLaneModManager.Importing.Reviewing;
using AzurLaneModManager.Mods;
using AzurLaneModManager.Mods.Classification;
using AzurLaneModManager.Mods.Drafts;
using AzurLaneModManager.Mvvm;
using AzurLaneModManager.Ships;
using AzurLaneModManager.Ui;
using AzurLaneModManager.Ui.Services;
using AzurLaneModManager.Ui.Theme;
using AzurLaneModManager.Ui.ViewModels;

namespace AzurLaneModManager.DesktopApp.ViewModels.Import;

/// <summary>
/// The review of an import: the mods the importer proposes for the chosen directory or file, each checked by the rules of
/// the review (<see cref="ImportReviewValidator"/>) again after every edit, with how many are ready, need a look or cannot
/// be uploaded yet. The names already taken on the mod server and the previews' small pictures are read in the background
/// once the review shows.
/// </summary>
public sealed class ImportReviewViewModel : ViewModelBase
{
    // What the importer left out, the kinds that need the user's look most first.
    private static readonly IReadOnlyList<ImportIssueKind> LeftOutKindOrder = [ImportIssueKind.Invalid, ImportIssueKind.NotRecognized, ImportIssueKind.Ignored];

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

    // Creating previews is processor-bound: one per two logical processors (about one per core). Each one at once holds a
    // decoded painting (about 150 MB); eight gave four times the speed of one at about 1.7 GB.
    private static readonly int PreviewsCreatedAtOnce = Math.Max(1, Environment.ProcessorCount / 2);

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
    private readonly DirectoryOpener _directoryOpener;
    private readonly IDialogService _dialogService;
    private readonly ThumbnailCreator _thumbnailCreator;
    private readonly ModCatalogClient _modCatalogClient;
    private readonly ModDraftClient _modDraftClient;
    private readonly DesktopApiDiscovery _discovery;
    private readonly ModUploadService _modUploadService;
    private readonly FailedUploadService _failedUploadService;
    private readonly ShipService _shipService;
    private readonly ModShipChooser _shipChooser;
    private readonly ShipNameFormatter _shipNameFormatter;
    private readonly BundlePreviewCreator _bundlePreviewCreator;
    private readonly CreatedPreviewStorage _createdPreviewStorage;
    private readonly IErrorReporter _errorReporter;
    // The previews created from the bundles in the shown review, which go when it is left without uploading them.
    private readonly List<string> _createdPreviewPaths = [];
    // The mod server the review was shown for, or null when it was not connected: the upload goes there.
    private DiscoveredApi? _api;
    // Whether the review's mods are on their way, so a second click does not send them again.
    private bool _isUploadStarted;
    // Whether previews are still being created from the bundles; nothing is uploaded meanwhile.
    private bool _isCreatingPreviews;
    // How many of the shown review's mods without a preview are done, counted as their results arrive, and how many
    // there are; importing a directory again can add to those while they are being created.
    private int _createdPreviewCount;
    private int _previewsToCreateCount;
    private IReadOnlyCollection<string> _takenNames = [];
    // Counts the reviews shown, so what is read in the background for an earlier one is dropped.
    private int _reviewNumber;
    // The review whose small pictures are being created, so showing the page again does not start them twice.
    private int _thumbnailReviewNumber;
    // How large the page shows the small pictures (in pixels), once it has said; 0 before.
    private uint _thumbnailSize;
    private string? _creatingPreviewsText;
    private string? _reimportingText;
    // What the importer put in no proposed mod, kept to replace a directory's part of it when that is imported again.
    private IReadOnlyList<ImportIssue> _leftOutIssues = [];
    // While several mods change at once, they are checked once at the end instead of after each.
    private bool _isChangingSeveral;
    private string _sourcePath = string.Empty;
    private string _summary = string.Empty;
    // Every mod of the review; the list shows those that pass the chips and the search (_shownMods).
    private IReadOnlyList<ReviewedModItem> _mods = [];
    private readonly FilteredItems<ReviewedModItem> _shownMods = new FilteredItems<ReviewedModItem>();
    private readonly HashSet<ModReviewState> _shownStates = [];
    private string _searchText = string.Empty;
    private string _resultSummary = string.Empty;
    private string _emptyText = string.Empty;
    private bool _hasNoShownMods;
    private ReviewedModItem? _selectedMod;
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
    private string? _takenNamesNote;

    /// <summary>
    /// The directory or file the mods were read from.
    /// </summary>
    public string SourcePath
    {
        get => _sourcePath;
        private set => SetProperty(ref _sourcePath, value);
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
    /// The mods the chips and the search let through. Only what the list shows: a hidden mod is still imported.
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

    public bool HasNoShownMods
    {
        get => _hasNoShownMods;
        private set => SetProperty(ref _hasNoShownMods, value);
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
    /// Whether some mods are ready, the review was shown while connected to the mod server, and the upload has not
    /// started yet.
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
    /// How far the previews created from the bundles are ("Extracting previews: 3 of 10"), while they are created; null
    /// otherwise.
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
    /// Read the chosen mod's directory again and, once the user has seen which mods that removes and adds, put the new
    /// mods in the place of every mod from it.
    /// </summary>
    public ICommand ReimportCommand { get; }

    /// <summary>
    /// Tick every imported mod split from a dump as checked.
    /// </summary>
    public ICommand MarkAllCheckedCommand { get; }

    /// <summary>
    /// Upload the mods that are ready, in the background, and go back to the import's start; the progress window shows
    /// how far it is, and the start says how it ended.
    /// </summary>
    public ICommand UploadCommand { get; }

    /// <summary>
    /// Back to the import's start, uploading nothing; the previews created in the review go.
    /// </summary>
    public ICommand CancelCommand { get; }

    /// <summary>
    /// Create the small pictures of the review's previews in the background, as large as it is given (in pixels), once
    /// per review: when the page shows, which knows how large it shows them.
    /// </summary>
    public ICommand CreateThumbnailsCommand { get; }

    public ImportReviewViewModel(
        INavigationService navigationService,
        ImportReviewValidator validator,
        ReviewedModFilter modFilter,
        ImportPlanner importPlanner,
        ReimportScope reimportScope,
        DirectoryOpener directoryOpener,
        IDialogService dialogService,
        ThumbnailCreator thumbnailCreator,
        ModCatalogClient modCatalogClient,
        ModDraftClient modDraftClient,
        DesktopApiDiscovery discovery,
        ModUploadService modUploadService,
        FailedUploadService failedUploadService,
        ShipService shipService,
        ModShipChooser shipChooser,
        ShipNameFormatter shipNameFormatter,
        BundlePreviewCreator bundlePreviewCreator,
        CreatedPreviewStorage createdPreviewStorage,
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
        _directoryOpener = directoryOpener;
        _dialogService = dialogService;
        _thumbnailCreator = thumbnailCreator;
        _modCatalogClient = modCatalogClient;
        _modDraftClient = modDraftClient;
        _discovery = discovery;
        _modUploadService = modUploadService;
        _failedUploadService = failedUploadService;
        _shipService = shipService;
        _shipChooser = shipChooser;
        _shipNameFormatter = shipNameFormatter;
        _bundlePreviewCreator = bundlePreviewCreator;
        _createdPreviewStorage = createdPreviewStorage;
        _errorReporter = errorReporter;

        SelectModCommand = CreateCommand<ReviewedModItem>(DisplayableText.Actions.ImportReview.ShowProposedMod, SelectMod);
        ShowLeftOutCommand = CreateCommand(DisplayableText.Actions.ImportReview.ShowLeftOut, ShowLeftOut);
        ToggleStateCommand = CreateCommand<ModReviewState>(DisplayableText.Actions.ImportReview.FilterProposedMods, ToggleState);
        OpenSourceDirectoryCommand = CreateAsyncCommand(DisplayableText.Actions.ImportReview.OpenSourceDirectory, OpenSourceDirectoryAsync);
        ReimportCommand = CreateAsyncCommand(DisplayableText.Actions.ImportReview.ImportDirectoryAgain, ReimportAsync);
        MarkAllCheckedCommand = CreateCommand(DisplayableText.Actions.ImportReview.MarkToCheckAsChecked, MarkAllChecked);
        UploadCommand = CreateAsyncCommand(DisplayableText.Actions.ImportReview.Upload, UploadAsync);
        CancelCommand = CreateAsyncCommand(DisplayableText.Actions.ImportReview.Leave, CancelAsync);
        CreateThumbnailsCommand = CreateCommand<uint>(DisplayableText.Actions.ImportReview.CreateThumbnails, StartThumbnails);

        // The view model lives as long as the app, so the subscription is never removed.
        eventBus.Subscribe<ShipsChanged>(OnShipsChanged, EventDelivery.OnMainThread);
    }

    /// <summary>
    /// Fill the review with the <paramref name="plan"/> the importer created for <paramref name="sourcePath"/>, before it is
    /// shown. Each proposed mod gets one reviewed mod for as long as the review shows: its edits go into the proposal's
    /// draft.
    /// </summary>
    public void Show(string sourcePath, ImportPlan plan)
    {
        MainThreadGuard.ThrowIfNotOnMainThread();

        ShowMods(sourcePath, CreateItems(plan), FindLeftOutIssues(plan));
    }

    /// <summary>
    /// Fill the review with <paramref name="mods"/> that were reviewed before, with their edits and why their last upload
    /// failed, before it is shown: the mods that were not uploaded, checked again. <paramref name="title"/> takes the
    /// place of the path they were read from; nothing was left out by an importer this time.
    /// </summary>
    public void ShowAgain(string title, IReadOnlyList<(ReviewedMod Mod, string LastFailure)> mods)
    {
        MainThreadGuard.ThrowIfNotOnMainThread();

        IEnumerable<ReviewedMod> reviewedQuery =
            from mod in mods
            select mod.Mod;

        Dictionary<string, ReviewedMod> keepersByPath = FindKeepers(reviewedQuery.ToList());

        IEnumerable<ReviewedModItem> query =
            from mod in mods
            select CreateItem(mod.Mod, [], keepersByPath, mod.LastFailure);

        List<ReviewedModItem> items = query.ToList();

        ShowMods(title, items, []);
    }

    // Shown as the library shows its mods: by name, ignoring letter case. A rename does not move a mod.
    private List<ReviewedModItem> CreateItems(ImportPlan plan)
    {
        Dictionary<string, ImportIssue> issuesByPath = new Dictionary<string, ImportIssue>(StringComparer.OrdinalIgnoreCase);
        foreach (ImportIssue issue in plan.Issues)
            issuesByPath.TryAdd(issue.Path, issue);

        IEnumerable<ReviewedMod> reviewedQuery =
            from proposedMod in plan.Mods
            select new ReviewedMod(proposedMod);

        IEnumerable<ReviewedMod> reviewedByNameQuery = reviewedQuery.OrderBy(reviewedMod => reviewedMod.Draft.Name, StringComparer.InvariantCultureIgnoreCase);

        List<ReviewedMod> reviewedMods = reviewedByNameQuery.ToList();
        Dictionary<string, ReviewedMod> keepersByPath = FindKeepers(reviewedMods);

        IEnumerable<ReviewedModItem> query =
            from reviewedMod in reviewedMods
            select CreateItem(reviewedMod, issuesByPath, keepersByPath, null);

        return query.ToList();
    }

    private static List<ImportIssue> FindLeftOutIssues(ImportPlan plan)
    {
        IEnumerable<ImportIssue> query =
            from issue in plan.Issues
            where !IsKeptByMod(issue, plan.Mods)
            select issue;

        return query.ToList();
    }

    private void ShowMods(string sourcePath, IReadOnlyList<ReviewedModItem> mods, IReadOnlyList<ImportIssue> leftOutIssues)
    {
        int reviewNumber = ++_reviewNumber;
        DeleteUnuploadedCreatedPreviews();

        foreach (ReviewedModItem mod in _mods)
            mod.Changed -= OnModChanged;

        foreach (ReviewedModItem mod in mods)
            mod.Changed += OnModChanged;

        SourcePath = sourcePath;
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
        TakenNamesNote = null;

        _isCreatingPreviews = false;
        List<ReviewedModItem> modsWithoutPreview = StartPictures(mods);

        DiscoveredApi? api = _discovery.State == ApiDiscoveryState.Found ? _discovery.Api : null;
        _api = api;
        CheckMods();
        if (api is null)
            TakenNamesNote = DisplayableText.Import.NotConnected;
        else
            Task.Run(() => ReadTakenNamesAsync(api, ProposedModIdsOf(mods), reviewNumber));

        if (modsWithoutPreview.Count > 0)
            Task.Run(() => CreatePreviews(modsWithoutPreview, reviewNumber));
    }

    // Every picture of these mods is still to come: a found preview's small picture, or a preview created from the
    // bundles. Returns the mods that need one created, which now count as still to do.
    private List<ReviewedModItem> StartPictures(IReadOnlyList<ReviewedModItem> mods)
    {
        foreach (ReviewedModItem mod in mods)
            mod.IsPictureLoading = true;

        IEnumerable<ReviewedModItem> withoutPreviewQuery =
            from mod in mods
            where mod.Mod.ProposedMod.PreviewImagePath is null
            select mod;

        List<ReviewedModItem> modsWithoutPreview = withoutPreviewQuery.ToList();

        if (!_isCreatingPreviews)
        {
            _createdPreviewCount = 0;
            _previewsToCreateCount = 0;
        }

        _previewsToCreateCount += modsWithoutPreview.Count;
        _isCreatingPreviews = _previewsToCreateCount > 0;
        CreatingPreviewsText = _isCreatingPreviews ? DisplayableText.Import.ExtractingPreviews(_createdPreviewCount, _previewsToCreateCount) : null;
        return modsWithoutPreview;
    }

    private void ShowLeftOutIssues(IReadOnlyList<ImportIssue> issues)
    {
        IEnumerable<ImportIssue> byPathQuery = issues.OrderBy(issue => issue.Path, StringComparer.InvariantCultureIgnoreCase);

        _leftOutIssues = byPathQuery.ToList();
        LeftOutGroups = CreateLeftOutGroups(SourcePath, _leftOutIssues);
        Summary = DisplayableText.Import.Found(_mods.Count, _leftOutIssues.Count);
    }

    private async Task OpenSourceDirectoryAsync()
    {
        if (_selectedMod is not null && !await _directoryOpener.OpenAsync(_selectedMod.SourcePath))
            await _dialogService.AlertAsync(DisplayableText.Import.SourceDirectoryNotOpenedTitle, DisplayableText.Import.NotFound, DisplayableText.Common.Ok);
    }

    // The directory is read first, and nothing changes until the user has seen what that removes and adds. The upload waits
    // meanwhile, and a review that was left or replaced by then is not touched.
    private async Task ReimportAsync()
    {
        string? directory = _selectedMod?.Mod.ProposedMod.ReimportDirectoryPath;
        if (directory is null || IsReimporting || _isUploadStarted)
            return;

        int reviewNumber = _reviewNumber;
        ShipIndex ships = _shipService.Index;
        ReimportingText = DisplayableText.Import.Reading(directory);
        CheckMods();
        try
        {
            ImportPlan plan = await Task.Run(() => _importPlanner.Plan(directory, ships, null));

            if (reviewNumber == _reviewNumber && await ConfirmReimportAsync(directory, plan) && reviewNumber == _reviewNumber)
                ReplaceMods(directory, plan);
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
        ShowLeftOutIssues([.. keptIssueQuery, .. FindLeftOutIssues(plan)]);
        StartNewPictures(newMods);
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

    // A preview created for it goes with it; one still on its way is dropped when it arrives (ShowCreatedPreview).
    private void RemoveMod(ReviewedModItem mod)
    {
        mod.Changed -= OnModChanged;

        ProposedMod proposedMod = mod.Mod.ProposedMod;
        if (proposedMod.IsPreviewCreated && proposedMod.PreviewImagePath is string path)
        {
            _createdPreviewStorage.Delete(path);
            _createdPreviewPaths.Remove(path);
        }
    }

    private void StartNewPictures(IReadOnlyList<ReviewedModItem> newMods)
    {
        int reviewNumber = _reviewNumber;
        List<ReviewedModItem> modsWithoutPreview = StartPictures(newMods);
        if (modsWithoutPreview.Count > 0)
            Task.Run(() => CreatePreviews(modsWithoutPreview, reviewNumber));

        if (_thumbnailSize > 0)
            Task.Run(() => CreateThumbnailsAsync(newMods, reviewNumber, _thumbnailSize));
    }

    // New ships can name the mods' ships, which showed by id until then; the ships the importer found stay as they are.
    private void OnShipsChanged(ShipsChanged shipsChanged)
    {
        foreach (ReviewedModItem mod in _mods)
            mod.ShowShips(shipsChanged.Index);

        ApplyFilters();
    }

    private void ShowEveryState()
    {
        _shownStates.Clear();
        _shownStates.UnionWith([ModReviewState.Ready, ModReviewState.ToCheck, ModReviewState.Invalid, ModReviewState.Excluded]);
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

    // A filter the user changed moves the details along, unless they show what was left out. A mod that only moved out of
    // the list by an edit stays in the details: see ApplyFilters.
    private void ApplyFiltersAndKeepSelectionShown()
    {
        ApplyFilters();
        if (!IsLeftOutShown && (_selectedMod is null || !ShownMods.Contains(_selectedMod)))
            SelectMod(ShownMods.FirstOrDefault());
    }

    // Also after every check, as an edit can change a mod's state; the details stay on an edited mod that leaves the list,
    // so it can be edited on and its tick taken back.
    private void ApplyFilters()
    {
        string searchQuery = _searchText.Trim();

        IEnumerable<ReviewedModItem> query =
            from mod in _mods
            where _modFilter.IsShown(mod.Mod, mod.State, _shownStates, searchQuery, _shipService.Index)
            select mod;

        List<ReviewedModItem> matches = query.ToList();

        _shownMods.Show(matches);

        ResultSummary = matches.Count == _mods.Count ? DisplayableText.ModList.ModCount(_mods.Count) : DisplayableText.ModList.MatchCount(matches.Count, _mods.Count);
        EmptyText = _mods.Count == 0 ? DisplayableText.Import.NoMods : DisplayableText.ModList.NoMatches;
        HasNoShownMods = matches.Count == 0;
    }

    // A few at a time (PreviewsCreatedAtOnce). A mod whose files give no picture, or cannot be read, stays without one.
    // The results are counted as they arrive, in the order they arrive.
    private void CreatePreviews(IReadOnlyList<ReviewedModItem> mods, int reviewNumber)
    {
        ParallelOptions options = new ParallelOptions { MaxDegreeOfParallelism = PreviewsCreatedAtOnce };
        try
        {
            Parallel.ForEach(mods, options, CreateModPreview);
        }
        catch (Exception exception)
        {
            _errorReporter.Report(exception, "Creating previews from the mods' bundles");
            MainThread.BeginInvokeOnMainThread(() => FinishCreatingPreviews(reviewNumber));
        }

        void CreateModPreview(ReviewedModItem mod, ParallelLoopState loopState)
        {
            if (reviewNumber != _reviewNumber)
            {
                loopState.Stop();
                return;
            }

            string? path = CreatePreview(mod.Mod.ProposedMod);
            MainThread.BeginInvokeOnMainThread(() => ShowCreatedPreview(reviewNumber, mod, path));
        }
    }

    // The path of the preview created and written for the mod, or null when its files give none. The files come from the
    // user: whatever drawing one mod's painting runs into (a texture without pixels, a size too large to hold) leaves
    // only that mod without a preview.
    private string? CreatePreview(ProposedMod proposedMod)
    {
        try
        {
            BundlePreview? preview = _bundlePreviewCreator.Create(proposedMod.Files, CancellationToken.None);
            return preview is null ? null : _createdPreviewStorage.Write(proposedMod.Id, preview.Picture);
        }
        catch (Exception exception)
        {
            _errorReporter.Report(exception, "Creating a preview from a mod's bundles");
            return null;
        }
    }

    // The mod takes its created preview, unless importing its directory again removed it meanwhile, and the count moves
    // on; once the last is created, the review may be uploaded.
    private void ShowCreatedPreview(int reviewNumber, ReviewedModItem mod, string? path)
    {
        if (reviewNumber != _reviewNumber || !_isCreatingPreviews)
        {
            if (path is not null)
                _createdPreviewStorage.Delete(path);

            return;
        }

        if (path is null)
        {
            mod.IsPictureLoading = false;
        }
        else if (!_mods.Contains(mod))
        {
            _createdPreviewStorage.Delete(path);
        }
        else
        {
            // It shows as loading until its small picture is there.
            mod.UseCreatedPreview(path);
            _createdPreviewPaths.Add(path);
            if (_thumbnailSize > 0)
                Task.Run(() => CreateThumbnailsAsync([mod], reviewNumber, _thumbnailSize));
        }

        _createdPreviewCount++;
        if (_createdPreviewCount < _previewsToCreateCount)
            CreatingPreviewsText = DisplayableText.Import.ExtractingPreviews(_createdPreviewCount, _previewsToCreateCount);
        else
            FinishCreatingPreviews(reviewNumber);
    }

    // Once every mod is done, or something unexpected stopped the rest: the mods not reached stay without a preview.
    private void FinishCreatingPreviews(int reviewNumber)
    {
        if (reviewNumber != _reviewNumber)
            return;

        foreach (ReviewedModItem reviewedMod in _mods)
        {
            if (reviewedMod.Mod.ProposedMod.PreviewImagePath is null)
                reviewedMod.IsPictureLoading = false;
        }

        _isCreatingPreviews = false;
        CreatingPreviewsText = null;
        CheckMods();
    }

    // The previews created in the shown review go with it, unless its mods were sent: those go once uploaded, and a
    // failed upload keeps its own.
    private void DeleteUnuploadedCreatedPreviews()
    {
        if (!_isUploadStarted)
        {
            foreach (string path in _createdPreviewPaths)
                _createdPreviewStorage.Delete(path);
        }

        _createdPreviewPaths.Clear();
    }

    private async Task CancelAsync()
    {
        _reviewNumber++;
        DeleteUnuploadedCreatedPreviews();
        await _navigationService.PopAsync();
    }

    private static HashSet<Guid> ProposedModIdsOf(IReadOnlyList<ReviewedModItem> mods)
    {
        IEnumerable<Guid> query =
            from mod in mods
            select mod.Mod.ProposedMod.Id;

        return query.ToHashSet();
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
    private static List<LeftOutGroup> CreateLeftOutGroups(string sourcePath, IReadOnlyList<ImportIssue> issues)
    {
        List<LeftOutGroup> groups = [];
        foreach (ImportIssueKind kind in LeftOutKindOrder)
        {
            IEnumerable<LeftOutItem> itemQuery =
                from issue in issues
                where issue.Kind == kind
                select CreateLeftOutItem(sourcePath, issue);

            List<LeftOutItem> items = itemQuery.ToList();
            if (items.Count > 0)
                groups.Add(new LeftOutGroup(DisplayableText.Import.LeftOutGroupTitle(LeftOutKindNames[kind], items.Count), LeftOutKindHints[kind], LeftOutKindColors[kind], items));
        }

        return groups;
    }

    // The mod with what the importer did not install of it, each with the reason the importer gave (issuesByPath, empty
    // for mods reviewed again): its unused files, and its files left out of it that no mod keeps (those of a mod without
    // a directory of its own). A file one mod cannot use can be another's unused file: a mod split by type has its
    // directory's files kept by the mod that keeps the name.
    private ReviewedModItem CreateItem(ReviewedMod mod, Dictionary<string, ImportIssue> issuesByPath, Dictionary<string, ReviewedMod> keepersByPath, string? lastFailure)
    {
        ProposedMod proposedMod = mod.ProposedMod;

        IEnumerable<LeftOutItem> unusedQuery =
            from path in proposedMod.UnusedFilePaths
            select new LeftOutItem(path, DescribeReason(issuesByPath, proposedMod.GetUnusedFileSourcePath(path), proposedMod.SourcePath));

        IEnumerable<LeftOutItem> leftOutQuery =
            from path in proposedMod.LeftOutFilePaths
            where !keepersByPath.ContainsKey(path)
            select new LeftOutItem(DescribePath(proposedMod.SourcePath, path), DescribeReason(issuesByPath, path, proposedMod.SourcePath));

        IEnumerable<ReviewedMod> keeperQuery =
            from path in proposedMod.LeftOutFilePaths
            where keepersByPath.ContainsKey(path)
            select keepersByPath[path];

        List<LeftOutItem> unusedFiles = unusedQuery.ToList();
        List<LeftOutItem> leftOutFiles = leftOutQuery.ToList();
        List<ReviewedMod> leftOutFileKeepers = keeperQuery.ToList();

        return new ReviewedModItem(mod, unusedFiles, leftOutFiles, leftOutFileKeepers, _shipService.Index, _shipChooser, _shipNameFormatter, _errorReporter, lastFailure);
    }

    // Each unused file on disk with the mod that keeps it.
    private static Dictionary<string, ReviewedMod> FindKeepers(IReadOnlyList<ReviewedMod> mods)
    {
        Dictionary<string, ReviewedMod> keepersByPath = new Dictionary<string, ReviewedMod>(StringComparer.OrdinalIgnoreCase);
        foreach (ReviewedMod mod in mods)
        {
            foreach (string path in mod.ProposedMod.UnusedFilePaths)
                keepersByPath.TryAdd(mod.ProposedMod.GetUnusedFileSourcePath(path), mod);
        }

        return keepersByPath;
    }

    // The importer's reason for the file, or for the directory above it within the mod's that it reported whole.
    private static string DescribeReason(Dictionary<string, ImportIssue> issuesByPath, string path, string modPath)
    {
        for (string? current = path; current is not null; current = Path.GetDirectoryName(current))
        {
            if (issuesByPath.TryGetValue(current, out ImportIssue? issue))
                return LeftOutReasons[issue.Reason](issue.Detail);

            if (string.Equals(current, modPath, StringComparison.OrdinalIgnoreCase))
                break;
        }

        return DisplayableText.Import.LeftOutNotGameFile;
    }

    // A mod's unused files are its own, not left out: the files, by where they are on disk (an exported mod's lie in its
    // unused directory), and a directory in the mod's own directory that the importer reported whole, once the mod keeps
    // a file in it.
    private static bool IsKeptByMod(ImportIssue issue, IReadOnlyList<ProposedMod> mods)
    {
        string directoryPrefix = Path.TrimEndingDirectorySeparator(issue.Path) + Path.DirectorySeparatorChar;
        foreach (ProposedMod mod in mods)
        {
            if (!issue.Path.StartsWith(Path.TrimEndingDirectorySeparator(mod.SourcePath) + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase))
                continue;

            if (mod.UnusedFileSourcePaths.Any(path => string.Equals(path, issue.Path, StringComparison.OrdinalIgnoreCase) || path.StartsWith(directoryPrefix, StringComparison.OrdinalIgnoreCase)))
                return true;
        }

        return false;
    }

    private static LeftOutItem CreateLeftOutItem(string rootPath, ImportIssue issue) =>
        new LeftOutItem(DescribePath(rootPath, issue.Path), LeftOutReasons[issue.Reason](issue.Detail));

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
        ToCheckText = DisplayableText.Import.ToCheckCount(toCheckCount);
        InvalidText = DisplayableText.Import.InvalidCount(invalidCount);
        ExcludedText = DisplayableText.Import.ExcludedCount(stateCounts.GetValueOrDefault(ModReviewState.Excluded));
        UploadSummary = DisplayableText.Import.UploadSummary(readyCount, readyCount + toCheckCount + invalidCount, toCheckCount, invalidCount);
        UploadText = DisplayableText.Import.Upload(readyCount);
        CanUpload = readyCount > 0 && _api is not null && !_isUploadStarted && !_isCreatingPreviews && !IsReimporting;
        CanMarkAllChecked = _mods.Any(IsWaitingForCheck);
        ApplyFilters();
    }

    // Only the mods that are ready go; the rest stay behind with the review.
    private async Task UploadAsync()
    {
        DiscoveredApi? api = _api;
        if (!CanUpload || api is null)
            return;

        IEnumerable<ReviewedMod> readyModQuery =
            from mod in _mods
            where mod.State == ModReviewState.Ready
            select mod.Mod;

        List<ReviewedMod> readyMods = readyModQuery.ToList();

        _isUploadStarted = true;
        CanUpload = false;
        StartUpload(api, readyMods);
        await _navigationService.PopAsync();
    }

    // The upload runs on in the background while the app is used; how it ends is published (ModsUploaded).
    private void StartUpload(DiscoveredApi api, IReadOnlyList<ReviewedMod> mods)
    {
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

    // The names of the mod server's mods and of its drafts, which it refuses for a new mod; not those of the drafts the
    // review's mods left when their upload failed, as their uploads go on with them.
    private async Task ReadTakenNamesAsync(DiscoveredApi api, HashSet<Guid> proposedModIds, int reviewNumber)
    {
        try
        {
            IReadOnlyList<Mod> libraryMods = await _modCatalogClient.GetModsAsync(api);
            IReadOnlyList<ModDraft> drafts = await _modDraftClient.GetDraftsAsync(api, CancellationToken.None);
            IReadOnlyDictionary<Guid, Guid> leftDraftIds = await _failedUploadService.GetLeftDraftsAsync(api);

            IEnumerable<Guid> ownDraftIdQuery =
                from leftDraft in leftDraftIds
                where proposedModIds.Contains(leftDraft.Key)
                select leftDraft.Value;

            HashSet<Guid> ownDraftIds = ownDraftIdQuery.ToHashSet();

            IEnumerable<string> libraryNameQuery =
                from mod in libraryMods
                select mod.Name;

            IEnumerable<string> draftNameQuery =
                from draft in drafts
                where !ownDraftIds.Contains(draft.Id)
                select draft.Name;

            IEnumerable<string> takenNameQuery = libraryNameQuery.Concat(draftNameQuery);
            List<string> takenNames = takenNameQuery.ToList();
            MainThread.BeginInvokeOnMainThread(() => ShowTakenNames(reviewNumber, takenNames, null));
        }
        catch (Exception exception) when (exception is HttpRequestException or TaskCanceledException or JsonException)
        {
            MainThread.BeginInvokeOnMainThread(() => ShowTakenNames(reviewNumber, [], DisplayableText.Import.TakenNamesFailed));
        }
        catch (Exception exception)
        {
            _errorReporter.Report(exception, "Reading the names taken on the mod server");
            MainThread.BeginInvokeOnMainThread(() => ShowTakenNames(reviewNumber, [], DisplayableText.Import.TakenNamesFailed));
        }
    }

    private void ShowTakenNames(int reviewNumber, IReadOnlyCollection<string> takenNames, string? note)
    {
        if (reviewNumber != _reviewNumber)
            return;

        _takenNames = takenNames;
        TakenNamesNote = note;
        CheckMods();
    }

    private void StartThumbnails(uint size)
    {
        if (_thumbnailReviewNumber == _reviewNumber)
            return;

        int reviewNumber = _reviewNumber;
        IReadOnlyList<ReviewedModItem> mods = _mods;
        _thumbnailReviewNumber = reviewNumber;
        _thumbnailSize = size;
        Task.Run(() => CreateThumbnailsAsync(mods, reviewNumber, size));
    }

    // One after the other, so a large mod pack does not decode all its previews at once. A preview that cannot be read
    // leaves its mod without a picture.
    private async Task CreateThumbnailsAsync(IReadOnlyList<ReviewedModItem> mods, int reviewNumber, uint size)
    {
        try
        {
            foreach (ReviewedModItem mod in mods)
            {
                string? previewPath = mod.Mod.ProposedMod.PreviewImagePath;
                if (previewPath is null || reviewNumber != _reviewNumber)
                    continue;

                byte[]? thumbnail = await CreateThumbnailAsync(previewPath, size);
                MainThread.BeginInvokeOnMainThread(() => ShowThumbnail(mod, thumbnail));
            }
        }
        catch (Exception exception)
        {
            _errorReporter.Report(exception, "Creating the previews' small pictures");
            MainThread.BeginInvokeOnMainThread(StopLoadingPictures);
        }

        // Only those with a preview by now: the others are still waiting for theirs to be created.
        void StopLoadingPictures()
        {
            foreach (ReviewedModItem mod in mods)
            {
                if (mod.Mod.ProposedMod.PreviewImagePath is not null)
                    mod.IsPictureLoading = false;
            }
        }
    }

    // A preview, found or created, stops showing as loading once its small picture is there, or turns out to be
    // unreadable.
    private static void ShowThumbnail(ReviewedModItem mod, byte[]? thumbnail)
    {
        if (thumbnail is not null)
            mod.Thumbnail = ImageSource.FromStream(() => new MemoryStream(thumbnail));

        mod.IsPictureLoading = false;
    }

    private async Task<byte[]?> CreateThumbnailAsync(string previewPath, uint size)
    {
        try
        {
            return await _thumbnailCreator.CreateAsync(previewPath, size);
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            return null;
        }
    }

    private static bool IsWaitingForCheck(ReviewedModItem mod) =>
        mod.IsIncluded && mod.NeedsCheck && !mod.IsChecked;
}
