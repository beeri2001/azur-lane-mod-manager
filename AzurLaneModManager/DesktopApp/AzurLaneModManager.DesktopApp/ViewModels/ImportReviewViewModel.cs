using System.Text.Json;
using System.Windows.Input;
using AzurLaneModManager.ApiContract.Discovery;
using AzurLaneModManager.DesktopApp.ApiIntegration;
using AzurLaneModManager.DesktopApp.ModUpload;
using AzurLaneModManager.DesktopApp.Services;
using AzurLaneModManager.DesktopApp.Storage;
using AzurLaneModManager.DisplayedTexts;
using AzurLaneModManager.Events;
using AzurLaneModManager.Importing.Models.Planning;
using AzurLaneModManager.Importing.Models.Previews;
using AzurLaneModManager.Importing.Models.Reviewing;
using AzurLaneModManager.Importing.Previews;
using AzurLaneModManager.Importing.Reviewing;
using AzurLaneModManager.Mods;
using AzurLaneModManager.Mvvm;
using AzurLaneModManager.Ships;
using AzurLaneModManager.Ui;
using AzurLaneModManager.Ui.Services;
using AzurLaneModManager.Ui.Theme;
using AzurLaneModManager.Ui.ViewModels;

namespace AzurLaneModManager.DesktopApp.ViewModels;

/// <summary>
/// The review of an import: the mods the importer proposes for the chosen directory or file, each checked by the rules of
/// the review (<see cref="ImportReviewValidator"/>) again after every edit, with how many are ready, need a look or cannot
/// be uploaded yet. The names already taken on the mod server and the previews' small pictures are read in the background
/// once the review shows.
/// </summary>
public sealed class ImportReviewViewModel : ViewModelBase
{
    // The layouts in which a mod is a whole directory, which can hold what the importer left out of that mod.
    private static readonly IReadOnlySet<ModLayout> OwnDirectoryLayouts = new HashSet<ModLayout> { ModLayout.ModDirectory, ModLayout.Variant, ModLayout.MetadataFile };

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
        [ImportIssueReason.UnknownGameDirectory] = detail => DisplayableText.Import.LeftOutUnknownGameDirectory(detail ?? string.Empty),
        [ImportIssueReason.DirectoryInGameDirectory] = detail => DisplayableText.Import.LeftOutDirectoryInGameDirectory(detail ?? string.Empty),
        [ImportIssueReason.NotInMetadataFile] = _ => DisplayableText.Import.LeftOutNotInMetadataFile,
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
    private readonly ThumbnailMaker _thumbnailMaker;
    private readonly ModCatalogClient _modCatalogClient;
    private readonly ModDraftClient _modDraftClient;
    private readonly DesktopApiDiscovery _discovery;
    private readonly ModUploadService _modUploadService;
    private readonly FailedUploadService _failedUploadService;
    private readonly SkinAnimationClassifier _skinAnimationClassifier;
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
    // How many of the shown review's mods without a preview are done, counted as their results arrive.
    private int _createdPreviewCount;
    private IReadOnlyCollection<string> _takenNames = [];
    // Counts the reviews shown, so what is read in the background for an earlier one is dropped.
    private int _reviewNumber;
    // The review whose small pictures are being made, so showing the page again does not start them twice.
    private int _thumbnailReviewNumber;
    // How large the page shows the small pictures (in pixels), once it has said; 0 before.
    private uint _thumbnailSize;
    private string? _creatingPreviewsText;
    // While several mods change at once, they are checked once at the end instead of after each.
    private bool _isChangingSeveral;
    private string _sourcePath = string.Empty;
    private string _summary = string.Empty;
    private IReadOnlyList<ReviewedModItem> _mods = [];
    private ReviewedModItem? _selectedMod;
    private IReadOnlyList<LeftOutGroup> _leftOutGroups = [];
    private bool _isLeftOutShown;
    private string _readyText = string.Empty;
    private string _toCheckText = string.Empty;
    private string _invalidText = string.Empty;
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

    public IReadOnlyList<ReviewedModItem> Mods
    {
        get => _mods;
        private set => SetProperty(ref _mods, value);
    }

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
    /// Show the details of the mod it is given.
    /// </summary>
    public ICommand SelectModCommand { get; }

    /// <summary>
    /// Show what the importer left out, instead of a mod.
    /// </summary>
    public ICommand ShowLeftOutCommand { get; }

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
    /// Make the small pictures of the review's previews in the background, as large as it is given (in pixels), once
    /// per review: when the page shows, which knows how large it shows them.
    /// </summary>
    public ICommand MakeThumbnailsCommand { get; }

    public ImportReviewViewModel(
        INavigationService navigationService,
        ImportReviewValidator validator,
        ThumbnailMaker thumbnailMaker,
        ModCatalogClient modCatalogClient,
        ModDraftClient modDraftClient,
        DesktopApiDiscovery discovery,
        ModUploadService modUploadService,
        FailedUploadService failedUploadService,
        SkinAnimationClassifier skinAnimationClassifier,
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
        _thumbnailMaker = thumbnailMaker;
        _modCatalogClient = modCatalogClient;
        _modDraftClient = modDraftClient;
        _discovery = discovery;
        _modUploadService = modUploadService;
        _failedUploadService = failedUploadService;
        _skinAnimationClassifier = skinAnimationClassifier;
        _shipService = shipService;
        _shipChooser = shipChooser;
        _shipNameFormatter = shipNameFormatter;
        _bundlePreviewCreator = bundlePreviewCreator;
        _createdPreviewStorage = createdPreviewStorage;
        _errorReporter = errorReporter;

        SelectModCommand = CreateCommand<ReviewedModItem>("Showing a proposed mod", SelectMod);
        ShowLeftOutCommand = CreateCommand("Showing what the importer left out", ShowLeftOut);
        MarkAllCheckedCommand = CreateCommand("Marking the mods to check as checked", MarkAllChecked);
        UploadCommand = CreateAsyncCommand("Uploading the reviewed mods", UploadAsync);
        CancelCommand = CreateAsyncCommand("Leaving the import review", CancelAsync);
        MakeThumbnailsCommand = CreateCommand<uint>("Making the previews' small pictures", StartThumbnails);

        // The view model lives as long as the app, so the subscription is never removed.
        eventBus.Subscribe<ShipsChanged>(OnShipsChanged, EventDelivery.OnMainThread);
    }

    /// <summary>
    /// Fill the review with the <paramref name="plan"/> the importer made for <paramref name="sourcePath"/>, before it is
    /// shown. Each proposed mod gets one reviewed mod for as long as the review shows: its edits go into the proposal's
    /// draft.
    /// </summary>
    public void Show(string sourcePath, ImportPlan plan)
    {
        MainThreadGuard.ThrowIfNotOnMainThread();

        Dictionary<ProposedMod, List<LeftOutItem>> leftOutFilesByMod = FindLeftOutFilesByMod(plan);

        IEnumerable<ReviewedModItem> query =
            from proposedMod in plan.Mods
            select new ReviewedModItem(new ReviewedMod(proposedMod), leftOutFilesByMod.GetValueOrDefault(proposedMod, []), _shipService.Index, _skinAnimationClassifier, _shipChooser, _shipNameFormatter, _errorReporter, null);

        List<ReviewedModItem> mods = query.ToList();

        ShowMods(sourcePath, mods, DisplayableText.Import.Found(plan.Mods.Count, plan.Issues.Count), CreateLeftOutGroups(sourcePath, plan.Issues));
    }

    /// <summary>
    /// Fill the review with <paramref name="mods"/> that were reviewed before, with their edits and why their last upload
    /// failed, before it is shown: the mods that were not uploaded, checked again. <paramref name="title"/> takes the
    /// place of the path they were read from; nothing was left out by an importer this time.
    /// </summary>
    public void ShowAgain(string title, IReadOnlyList<(ReviewedMod Mod, string LastFailure)> mods)
    {
        MainThreadGuard.ThrowIfNotOnMainThread();

        IEnumerable<ReviewedModItem> query =
            from mod in mods
            select new ReviewedModItem(mod.Mod, [], _shipService.Index, _skinAnimationClassifier, _shipChooser, _shipNameFormatter, _errorReporter, mod.LastFailure);

        List<ReviewedModItem> items = query.ToList();

        ShowMods(title, items, DisplayableText.Import.Found(items.Count, 0), []);
    }

    private void ShowMods(string sourcePath, IReadOnlyList<ReviewedModItem> mods, string summary, IReadOnlyList<LeftOutGroup> leftOutGroups)
    {
        int reviewNumber = ++_reviewNumber;
        DeleteUnuploadedCreatedPreviews();

        foreach (ReviewedModItem mod in _mods)
            mod.Changed -= OnModChanged;

        foreach (ReviewedModItem mod in mods)
            mod.Changed += OnModChanged;

        SourcePath = sourcePath;
        Summary = summary;
        Mods = mods;
        LeftOutGroups = leftOutGroups;
        // With no mods proposed, what was left out is all there is to see.
        if (mods.Count == 0 && HasLeftOut)
            ShowLeftOut();
        else
            SelectMod(mods.FirstOrDefault());
        _takenNames = [];
        _isUploadStarted = false;
        TakenNamesNote = null;

        IEnumerable<ReviewedModItem> withoutPreviewQuery =
            from mod in mods
            where mod.Mod.ProposedMod.PreviewImagePath is null
            select mod;

        List<ReviewedModItem> modsWithoutPreview = withoutPreviewQuery.ToList();
        foreach (ReviewedModItem mod in modsWithoutPreview)
            mod.IsCreatingPreview = true;

        _isCreatingPreviews = modsWithoutPreview.Count > 0;
        _createdPreviewCount = 0;
        CreatingPreviewsText = _isCreatingPreviews ? DisplayableText.Import.ExtractingPreviews(0, modsWithoutPreview.Count) : null;

        DiscoveredApi? api = _discovery.State == ApiDiscoveryState.Found ? _discovery.Api : null;
        _api = api;
        CheckMods();
        if (api is null)
            TakenNamesNote = DisplayableText.Import.NotConnected;
        else
            Task.Run(() => ReadTakenNamesAsync(api, ProposedModIdsOf(mods), reviewNumber));

        if (_isCreatingPreviews)
            Task.Run(() => CreatePreviews(modsWithoutPreview, reviewNumber));
    }

    // New ships can name the mods' ships, which showed by id until then; the ships the importer found stay as they are.
    private void OnShipsChanged(ShipsChanged shipsChanged)
    {
        foreach (ReviewedModItem mod in _mods)
            mod.ShowShips(shipsChanged.Index);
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
            MainThread.BeginInvokeOnMainThread(() => ShowCreatedPreview(reviewNumber, mod, path, mods.Count));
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

    // The mod takes its created preview, and the count moves on; once the last is created, the review may be uploaded.
    private void ShowCreatedPreview(int reviewNumber, ReviewedModItem mod, string? path, int count)
    {
        if (reviewNumber != _reviewNumber || !_isCreatingPreviews)
        {
            if (path is not null)
                _createdPreviewStorage.Delete(path);

            return;
        }

        if (path is null)
        {
            mod.IsCreatingPreview = false;
        }
        else
        {
            // It shows as loading until its small picture is there.
            mod.UseCreatedPreview(path);
            _createdPreviewPaths.Add(path);
            if (_thumbnailSize > 0)
                Task.Run(() => MakeThumbnailsAsync([mod], reviewNumber, _thumbnailSize));
        }

        _createdPreviewCount++;
        if (_createdPreviewCount < count)
            CreatingPreviewsText = DisplayableText.Import.ExtractingPreviews(_createdPreviewCount, count);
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
                reviewedMod.IsCreatingPreview = false;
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

    // One group per kind, in the plan's order (by path) within each.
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

    // A file of a mod that cannot be one of its game files belongs to that mod. Any other file or directory the importer
    // left out belongs to the mod found in the nearest directory above it, when that directory is the mod's own: not when
    // several mods were found there (the skins of a dump), nor when it only holds the mod (a loose bundle's directory,
    // which may hold anything else).
    private static Dictionary<ProposedMod, List<LeftOutItem>> FindLeftOutFilesByMod(ImportPlan plan)
    {
        Dictionary<string, List<ProposedMod>> modsByDirectory = new Dictionary<string, List<ProposedMod>>(StringComparer.OrdinalIgnoreCase);
        Dictionary<string, ProposedMod> modsByLeftOutFile = new Dictionary<string, ProposedMod>(StringComparer.OrdinalIgnoreCase);
        foreach (ProposedMod mod in plan.Mods)
        {
            if (!modsByDirectory.TryGetValue(mod.SourcePath, out List<ProposedMod>? directoryMods))
            {
                directoryMods = [];
                modsByDirectory[mod.SourcePath] = directoryMods;
            }

            directoryMods.Add(mod);
            foreach (string leftOutFilePath in mod.LeftOutFilePaths)
                modsByLeftOutFile[leftOutFilePath] = mod;
        }

        Dictionary<ProposedMod, List<LeftOutItem>> leftOutFilesByMod = [];
        foreach (ImportIssue issue in plan.Issues)
        {
            ProposedMod? mod = modsByLeftOutFile.GetValueOrDefault(issue.Path) ?? FindOwningMod(modsByDirectory, issue.Path);
            if (mod is null)
                continue;

            if (!leftOutFilesByMod.TryGetValue(mod, out List<LeftOutItem>? items))
            {
                items = [];
                leftOutFilesByMod[mod] = items;
            }

            items.Add(CreateLeftOutItem(mod.SourcePath, issue));
        }

        return leftOutFilesByMod;
    }

    private static ProposedMod? FindOwningMod(Dictionary<string, List<ProposedMod>> modsByDirectory, string path)
    {
        for (string? directory = Path.GetDirectoryName(path); directory is not null; directory = Path.GetDirectoryName(directory))
        {
            if (modsByDirectory.TryGetValue(directory, out List<ProposedMod>? directoryMods))
                return directoryMods.Count == 1 && OwnDirectoryLayouts.Contains(directoryMods[0].Layout) ? directoryMods[0] : null;
        }

        return null;
    }

    // Its path within rootPath; when rootPath is the file itself (an import of a single file), its name.
    private static LeftOutItem CreateLeftOutItem(string rootPath, ImportIssue issue)
    {
        string relativePath = Path.GetRelativePath(rootPath, issue.Path);
        string path = relativePath == "." ? Path.GetFileName(issue.Path) : relativePath;

        return new LeftOutItem(path, LeftOutReasons[issue.Reason](issue.Detail));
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
        UploadSummary = DisplayableText.Import.UploadSummary(readyCount, readyCount + toCheckCount + invalidCount, toCheckCount, invalidCount);
        UploadText = DisplayableText.Import.Upload(readyCount);
        CanUpload = readyCount > 0 && _api is not null && !_isUploadStarted && !_isCreatingPreviews;
        CanMarkAllChecked = _mods.Any(IsWaitingForCheck);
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
        Task.Run(() => MakeThumbnailsAsync(mods, reviewNumber, size));
    }

    // One after the other, so a large mod pack does not decode all its previews at once. A preview that cannot be read
    // leaves its mod without a picture.
    private async Task MakeThumbnailsAsync(IReadOnlyList<ReviewedModItem> mods, int reviewNumber, uint size)
    {
        try
        {
            foreach (ReviewedModItem mod in mods)
            {
                string? previewPath = mod.Mod.ProposedMod.PreviewImagePath;
                if (previewPath is null || reviewNumber != _reviewNumber)
                    continue;

                byte[]? thumbnail = await MakeThumbnailAsync(previewPath, size);
                MainThread.BeginInvokeOnMainThread(() => ShowThumbnail(mod, thumbnail));
            }
        }
        catch (Exception exception)
        {
            _errorReporter.Report(exception, "Making the previews' small pictures");
            MainThread.BeginInvokeOnMainThread(StopLoadingPictures);
        }

        // Only those with a preview by now: the others are still waiting for theirs to be created.
        void StopLoadingPictures()
        {
            foreach (ReviewedModItem mod in mods)
            {
                if (mod.Mod.ProposedMod.PreviewImagePath is not null)
                    mod.IsCreatingPreview = false;
            }
        }
    }

    // A created preview stops showing as loading once its small picture is there, or turns out to be unreadable.
    private static void ShowThumbnail(ReviewedModItem mod, byte[]? thumbnail)
    {
        if (thumbnail is not null)
            mod.Thumbnail = ImageSource.FromStream(() => new MemoryStream(thumbnail));

        mod.IsCreatingPreview = false;
    }

    private async Task<byte[]?> MakeThumbnailAsync(string previewPath, uint size)
    {
        try
        {
            return await _thumbnailMaker.MakeAsync(previewPath, size);
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            return null;
        }
    }

    private static bool IsWaitingForCheck(ReviewedModItem mod) =>
        mod.IsIncluded && mod.NeedsCheck && !mod.IsChecked;
}
