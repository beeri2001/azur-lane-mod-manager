using System.Text.Json;
using System.Windows.Input;
using AzurLaneModManager.ApiContract.Discovery;
using AzurLaneModManager.DesktopApp.ApiIntegration;
using AzurLaneModManager.DesktopApp.Services;
using AzurLaneModManager.DisplayedTexts;
using AzurLaneModManager.Importing.Models.Planning;
using AzurLaneModManager.Importing.Models.Reviewing;
using AzurLaneModManager.Importing.Reviewing;
using AzurLaneModManager.Mods;
using AzurLaneModManager.Mvvm;
using AzurLaneModManager.Ui;
using AzurLaneModManager.Ui.Services;

namespace AzurLaneModManager.DesktopApp.ViewModels;

/// <summary>
/// The review of an import: the mods the importer proposes for the chosen directory or file, each checked by the rules of
/// the review (<see cref="ImportReviewValidator"/>) again after every edit, with how many are ready, need a look or cannot
/// be uploaded yet. The names already taken on the mod server and the previews' small pictures are read in the background
/// once the review shows.
/// </summary>
public sealed class ImportReviewViewModel : ViewModelBase
{
    // Twice as large as the details show it, so it stays sharp; the list shows it smaller.
    private const uint ThumbnailSize = 168;

    private readonly INavigationService _navigationService;
    private readonly ImportReviewValidator _validator;
    private readonly ThumbnailMaker _thumbnailMaker;
    private readonly ModCatalogClient _modCatalogClient;
    private readonly ModDraftClient _modDraftClient;
    private readonly DesktopApiDiscovery _discovery;
    private readonly IErrorReporter _errorReporter;
    private IReadOnlyCollection<string> _takenNames = [];
    // Counts the reviews shown, so what is read in the background for an earlier one is dropped.
    private int _reviewNumber;
    // While several mods change at once, they are checked once at the end instead of after each.
    private bool _isChangingSeveral;
    private string _sourcePath = string.Empty;
    private string _summary = string.Empty;
    private IReadOnlyList<ReviewedModItem> _mods = [];
    private ReviewedModItem? _selectedMod;
    private string _readyText = string.Empty;
    private string _toCheckText = string.Empty;
    private string _invalidText = string.Empty;
    private string _uploadSummary = string.Empty;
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
                OnPropertyChanged(nameof(HasNoSelectedMod));
            }

            if (_selectedMod is not null)
                _selectedMod.IsSelected = true;
        }
    }

    public bool HasSelectedMod => _selectedMod is not null;

    public bool HasNoSelectedMod => _selectedMod is null;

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
    /// Show the details of the mod it is given.
    /// </summary>
    public ICommand SelectModCommand { get; }

    /// <summary>
    /// Tick every imported mod split from a dump as checked.
    /// </summary>
    public ICommand MarkAllCheckedCommand { get; }

    /// <summary>
    /// Back to the import's start, uploading nothing.
    /// </summary>
    public ICommand CancelCommand { get; }

    public ImportReviewViewModel(
        INavigationService navigationService,
        ImportReviewValidator validator,
        ThumbnailMaker thumbnailMaker,
        ModCatalogClient modCatalogClient,
        ModDraftClient modDraftClient,
        DesktopApiDiscovery discovery,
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
        _errorReporter = errorReporter;

        SelectModCommand = CreateCommand<ReviewedModItem>("Showing a proposed mod", mod => SelectedMod = mod);
        MarkAllCheckedCommand = CreateCommand("Marking the split mods as checked", MarkAllChecked);
        CancelCommand = CreateAsyncCommand("Leaving the import review", _navigationService.PopAsync);
    }

    /// <summary>
    /// Fill the review with the <paramref name="plan"/> the importer made for <paramref name="sourcePath"/>, before it is
    /// shown. Each proposed mod gets one reviewed mod for as long as the review shows: its edits go into the proposal's
    /// draft.
    /// </summary>
    public void Show(string sourcePath, ImportPlan plan)
    {
        MainThreadGuard.ThrowIfNotOnMainThread();

        int reviewNumber = ++_reviewNumber;

        IEnumerable<ReviewedModItem> query =
            from proposedMod in plan.Mods
            select new ReviewedModItem(new ReviewedMod(proposedMod), _errorReporter);

        List<ReviewedModItem> mods = query.ToList();

        foreach (ReviewedModItem mod in _mods)
            mod.Changed -= OnModChanged;

        foreach (ReviewedModItem mod in mods)
            mod.Changed += OnModChanged;

        SourcePath = sourcePath;
        Summary = DisplayableText.Import.Found(plan.Mods.Count, plan.Issues.Count);
        Mods = mods;
        SelectedMod = mods.FirstOrDefault();
        _takenNames = [];
        TakenNamesNote = null;
        CheckMods();

        DiscoveredApi? api = _discovery.State == ApiDiscoveryState.Found ? _discovery.Api : null;
        if (api is null)
            TakenNamesNote = DisplayableText.Import.NotConnected;
        else
            Task.Run(() => ReadTakenNamesAsync(api, reviewNumber));

        Task.Run(() => MakeThumbnailsAsync(mods, reviewNumber));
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
        CanMarkAllChecked = _mods.Any(IsWaitingForCheck);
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

    // The names of the mod server's mods and of its unfinished uploads, which it refuses for a new mod.
    private async Task ReadTakenNamesAsync(DiscoveredApi api, int reviewNumber)
    {
        try
        {
            IReadOnlyList<Mod> libraryMods = await _modCatalogClient.GetModsAsync(api);
            IReadOnlyList<ModDraft> drafts = await _modDraftClient.GetDraftsAsync(api, CancellationToken.None);

            IEnumerable<string> libraryNameQuery =
                from mod in libraryMods
                select mod.Name;

            IEnumerable<string> draftNameQuery =
                from draft in drafts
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

    // One after the other, so a large mod pack does not decode all its previews at once. A preview that cannot be read
    // leaves its mod without a picture.
    private async Task MakeThumbnailsAsync(IReadOnlyList<ReviewedModItem> mods, int reviewNumber)
    {
        try
        {
            foreach (ReviewedModItem mod in mods)
            {
                string? previewPath = mod.Mod.ProposedMod.PreviewImagePath;
                if (previewPath is null || reviewNumber != _reviewNumber)
                    continue;

                byte[]? thumbnail = await MakeThumbnailAsync(previewPath);
                if (thumbnail is not null)
                    MainThread.BeginInvokeOnMainThread(() => mod.Thumbnail = ImageSource.FromStream(() => new MemoryStream(thumbnail)));
            }
        }
        catch (Exception exception)
        {
            _errorReporter.Report(exception, "Making the previews' small pictures");
        }
    }

    private async Task<byte[]?> MakeThumbnailAsync(string previewPath)
    {
        try
        {
            return await _thumbnailMaker.MakeAsync(previewPath, ThumbnailSize);
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            return null;
        }
    }

    private static bool IsWaitingForCheck(ReviewedModItem mod) =>
        mod.IsIncluded && mod.NeedsCheck && !mod.IsChecked;
}
