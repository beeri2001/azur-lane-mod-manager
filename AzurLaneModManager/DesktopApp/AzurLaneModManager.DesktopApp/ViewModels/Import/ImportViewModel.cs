using System.ComponentModel;
using System.Text.Json;
using System.Windows.Input;
using AzurLaneModManager.ApiContract.GameFileImport;
using AzurLaneModManager.ApiSearch.Discovery;
using AzurLaneModManager.DesktopApp.ApiIntegration.Clients;
using AzurLaneModManager.DesktopApp.ApiIntegration.Discovery;
using AzurLaneModManager.DesktopApp.ApiIntegration.FetchableResources;
using AzurLaneModManager.DesktopApp.GameFileImport;
using AzurLaneModManager.DesktopApp.ModUpload;
using AzurLaneModManager.DesktopApp.Navigation;
using AzurLaneModManager.DesktopApp.Services;
using AzurLaneModManager.DesktopApp.Storage;
using AzurLaneModManager.DesktopApp.Uploads;
using AzurLaneModManager.DisplayedTexts;
using AzurLaneModManager.Events;
using AzurLaneModManager.Importing.Models.Planning;
using AzurLaneModManager.Importing.Models.Reviewing;
using AzurLaneModManager.Importing.Planning;
using AzurLaneModManager.Importing.Reviewing;
using AzurLaneModManager.Mvvm;
using AzurLaneModManager.ShipsAndCharacters;
using AzurLaneModManager.Ui;
using AzurLaneModManager.Ui.Services;
using AzurLaneModManager.Ui.Theme;

namespace AzurLaneModManager.DesktopApp.ViewModels.Import;

/// <summary>
/// The import's start: the user chooses a directory or files (or drops directories and files on the page), the importer reads them as one, and the review of the mods
///  it proposes opens.
/// Once an upload of reviewed mods ends, the start says how it went.
/// Under it are the mods that were not uploaded, kept on this PC to check again or forget, and the uploads the mod server holds unfinished, to drop.
/// </summary>
public sealed class ImportViewModel : ViewModelBase
{
    private static readonly IReadOnlyDictionary<ModUploadOutcome, string> NotUploadedReasons = new Dictionary<ModUploadOutcome, string>
    {
        [ModUploadOutcome.NameTaken] = DisplayableText.Import.NotUploadedNameTaken,
        [ModUploadOutcome.FileUnreadable] = DisplayableText.Import.NotUploadedFileUnreadable,
        [ModUploadOutcome.Failed] = DisplayableText.Import.NotUploadedFailed
    };

    private readonly ImportPlanner _importPlanner;
    private readonly ShipAndCharacterService _shipAndCharacterService;
    private readonly OutdatedResourceRefresher _outdatedResourceRefresher;
    private readonly PathPicker _pathPicker;
    private readonly INavigationService _navigationService;
    private readonly ImportReviewViewModel _importReviewViewModel;
    private readonly SectionNavigator _sectionNavigator;
    private readonly FailedUploadService _failedUploadService;
    private readonly CreatedPreviewStorage _createdPreviewStorage;
    private readonly CommonDirectoryFinder _commonDirectoryFinder;
    private readonly GameFileImportService _gameFileImportService;
    private readonly DesktopApiDiscovery _discovery;
    private readonly IDialogService _dialogService;
    private readonly SemaphoreSlim _failedUploadsLoadLock = new SemaphoreSlim(1, 1);
    private string? _readingText;
    private string? _readingProgressText;
    // Cancels the reading under way; null while nothing is read.
    private CancellationTokenSource? _readingCancellation;
    private string? _problem;
    // A review that was ready while another section showed; it opens when the import shows again.
    private bool _isReviewWaiting;
    private string? _uploadResult;
    private bool _isUploadComplete;
    private IReadOnlyList<FailedUploadItem> _failedUploads = [];

    /// <summary>
    /// What is being read, while the importer reads it; null otherwise.
    /// Nothing else can be chosen meanwhile.
    /// </summary>
    public string? ReadingText
    {
        get => _readingText;
        private set
        {
            if (SetProperty(ref _readingText, value))
                OnPropertyChanged(nameof(IsReading));
        }
    }

    public bool IsReading => _readingText is not null;

    /// <summary>
    /// How many of the bundles the importer has read, while it reads them ("Reading the bundles: 120 of 480"); null before that, and when it is not reading.
    /// </summary>
    public string? ReadingProgressText
    {
        get => _readingProgressText;
        private set
        {
            if (SetProperty(ref _readingProgressText, value))
                OnPropertyChanged(nameof(HasReadingProgress));
        }
    }

    public bool HasReadingProgress => _readingProgressText is not null;

    /// <summary>
    /// Whether Cancel was pressed and the reading has not stopped yet.
    /// </summary>
    public bool IsCancellingReading => _readingCancellation is not null && _readingCancellation.IsCancellationRequested;

    /// <summary>
    /// Whether Cancel can be pressed: not once it was.
    /// </summary>
    public bool CanCancelReading => !IsCancellingReading;

    /// <summary>
    /// Why the last choice could not be read, or null.
    /// </summary>
    public string? Problem
    {
        get => _problem;
        private set
        {
            if (SetProperty(ref _problem, value))
                OnPropertyChanged(nameof(HasProblem));
        }
    }

    public bool HasProblem => _problem is not null;

    /// <summary>
    /// How the last upload went ("Uploaded 10 of 11 mods."), or null before the first one ended.
    /// </summary>
    public string? UploadResult
    {
        get => _uploadResult;
        private set
        {
            if (SetProperty(ref _uploadResult, value))
                OnPropertyChanged(nameof(HasUploadResult));
        }
    }

    public bool HasUploadResult => _uploadResult is not null;

    /// <summary>
    /// Whether the last upload uploaded every mod it was given.
    /// </summary>
    public bool IsUploadComplete
    {
        get => _isUploadComplete;
        private set
        {
            if (SetProperty(ref _isUploadComplete, value))
                OnPropertyChanged(nameof(UploadResultColor));
        }
    }

    public Color UploadResultColor => _isUploadComplete ? AppColors.StatusInstalled : AppColors.StatusWarning;

    /// <summary>
    /// The mods whose upload failed, each with why, kept on this PC until they are uploaded or forgotten.
    /// </summary>
    public IReadOnlyList<FailedUploadItem> FailedUploads
    {
        get => _failedUploads;
        private set
        {
            if (!SetProperty(ref _failedUploads, value))
                return;

            OnPropertyChanged(nameof(HasFailedUploads));
            OnPropertyChanged(nameof(HasLists));
        }
    }

    public bool HasFailedUploads => _failedUploads.Count > 0;

    /// <summary>
    /// Whether there are mods not uploaded or unfinished uploads to list; the lists then share the page with the drop area.
    /// </summary>
    public bool HasLists => HasFailedUploads || UnfinishedUploads.HasUploads;

    /// <summary>
    /// The uploads the mod server holds unfinished, listed under the drop area.
    /// </summary>
    public UnfinishedUploadsViewModel UnfinishedUploads { get; }

    /// <summary>
    /// The files from Android waiting on the mod server to be imported.
    /// </summary>
    public WaitingGameFilesViewModel WaitingGameFiles { get; }

    /// <summary>
    /// Download the files from Android and open the review of them.
    /// </summary>
    public ICommand ImportGameFilesCommand { get; }

    /// <summary>
    /// Delete the files from Android from the mod server, without importing them.
    /// </summary>
    public ICommand DiscardGameFilesCommand { get; }

    /// <summary>
    /// Read again which files from Android wait, for when the start shows.
    /// </summary>
    public ICommand LoadWaitingGameFilesCommand { get; }

    public ICommand ChooseDirectoryCommand { get; }

    public ICommand ChooseFilesCommand { get; }

    /// <summary>
    /// Stop the reading under way; the start shows again, without a review.
    /// </summary>
    public ICommand CancelReadingCommand { get; }

    /// <summary>
    /// <see cref="OpenWaitingReviewAsync"/>, for when the import's start shows.
    /// </summary>
    public ICommand OpenWaitingReviewCommand { get; }

    /// <summary>
    /// Read the failed uploads kept on this PC, for when the import's start shows.
    /// </summary>
    public ICommand LoadFailedUploadsCommand { get; }

    /// <summary>
    /// Open the review with the mods that were not uploaded, as they were reviewed, to change them and import them again.
    /// </summary>
    public ICommand CheckAgainCommand { get; }

    /// <summary>
    /// Stop keeping the failed upload it is given.
    /// </summary>
    public ICommand ForgetCommand { get; }

    public ImportViewModel(
        ImportPlanner importPlanner,
        ShipAndCharacterService shipAndCharacterService,
        OutdatedResourceRefresher outdatedResourceRefresher,
        PathPicker pathPicker,
        INavigationService navigationService,
        ImportReviewViewModel importReviewViewModel,
        SectionNavigator sectionNavigator,
        UnfinishedUploadsViewModel unfinishedUploads,
        WaitingGameFilesViewModel waitingGameFiles,
        GameFileImportService gameFileImportService,
        DesktopApiDiscovery discovery,
        FailedUploadService failedUploadService,
        CreatedPreviewStorage createdPreviewStorage,
        CommonDirectoryFinder commonDirectoryFinder,
        IDialogService dialogService,
        IEventBus eventBus,
        IErrorReporter errorReporter,
        ICommandFailureHandler commandFailureHandler)
        : base(errorReporter, commandFailureHandler)
    {
        _importPlanner = importPlanner;
        _shipAndCharacterService = shipAndCharacterService;
        _outdatedResourceRefresher = outdatedResourceRefresher;
        _pathPicker = pathPicker;
        _navigationService = navigationService;
        _importReviewViewModel = importReviewViewModel;
        _sectionNavigator = sectionNavigator;
        UnfinishedUploads = unfinishedUploads;
        WaitingGameFiles = waitingGameFiles;
        _gameFileImportService = gameFileImportService;
        _discovery = discovery;
        _failedUploadService = failedUploadService;
        _createdPreviewStorage = createdPreviewStorage;
        _commonDirectoryFinder = commonDirectoryFinder;
        _dialogService = dialogService;

        ChooseDirectoryCommand = CreateAsyncCommand(DisplayableText.Actions.Import.ChooseDirectory, ImportChosenDirectoryAsync);
        ChooseFilesCommand = CreateAsyncCommand(DisplayableText.Actions.Import.ChooseFiles, ImportChosenFilesAsync);
        CancelReadingCommand = CreateCommand(DisplayableText.Actions.Import.CancelReading, CancelReading);
        OpenWaitingReviewCommand = CreateAsyncCommand(DisplayableText.Actions.Import.OpenReview, OpenWaitingReviewAsync);
        LoadFailedUploadsCommand = CreateAsyncCommand(DisplayableText.Actions.Import.ReadFailedUploads, LoadFailedUploadsAsync);
        CheckAgainCommand = CreateAsyncCommand(DisplayableText.Actions.Import.CheckFailedUploadsAgain, CheckAgainAsync);
        ForgetCommand = CreateAsyncCommand<FailedUploadItem>(DisplayableText.Actions.Import.ForgetFailedUpload, ForgetAsync);
        ImportGameFilesCommand = CreateAsyncCommand(DisplayableText.Actions.Import.ImportGameFiles, ImportGameFilesAsync);
        DiscardGameFilesCommand = CreateAsyncCommand(DisplayableText.Actions.Import.DiscardGameFiles, DiscardGameFilesAsync);
        LoadWaitingGameFilesCommand = CreateAsyncCommand(DisplayableText.Actions.Import.ReadGameFiles, WaitingGameFiles.LoadAsync);

        // The view model lives as long as the app, as does the unfinished uploads' one, so the subscriptions are never removed.
        eventBus.Subscribe<ModsUploaded>(ShowUploadResult, EventDelivery.OnMainThread);
        eventBus.Subscribe<FailedUploadsChanged>(_ => LoadFailedUploadsAsync(), EventDelivery.OnMainThread);
        UnfinishedUploads.PropertyChanged += OnUnfinishedUploadsChanged;
    }

    /// <summary>
    /// Read the directories and files at <paramref name="paths"/> as one and open the review of what they hold; when another section shows by the time they are read,
    ///  the review opens once the import shows again (<see cref="OpenWaitingReviewAsync"/>).
    /// Several are named after the directory that holds them all, and the review shows its paths within it.
    /// Does nothing while something else is being read.
    /// Returns whether the review was filled, to show now or once the import shows again; false when nothing was read, or the reading was cancelled or failed.
    /// </summary>
    /// <param name="paths">One or more full paths.</param>
    public async Task<bool> ImportAsync(IReadOnlyList<string> paths)
    {
        MainThreadGuard.ThrowIfNotOnMainThread();

        if (IsReading)
            return false;

        string? rootPath = paths[0];
        string source = paths[0];
        if (paths.Count > 1)
        {
            rootPath = _commonDirectoryFinder.Find(paths);
            source = DisplayableText.Import.SeveralItems(rootPath, paths.Count);
        }

        ReadingText = DisplayableText.Import.Reading(source);
        Problem = null;
        using CancellationTokenSource readingCancellation = new CancellationTokenSource();
        _readingCancellation = readingCancellation;
        try
        {
            // The plan depends on the game's ships and characters: the newest ones are fetched first, as mods are often imported right after the game added their skins,
            //  and there is no import before the mod server has sent both.
            await _outdatedResourceRefresher.RefreshAsync(readingCancellation.Token);
            if (!_shipAndCharacterService.Index.HasShipsAndCharacters)
            {
                Problem = DisplayableText.Import.NoShipOrCharacterList;
                return false;
            }

            Progress<ImportPlanningProgress> progress = new Progress<ImportPlanningProgress>(ShowReadingProgress);
            ImportPlan plan = await Task.Run(() => _importPlanner.Plan(paths, progress, readingCancellation.Token));
            // A Cancel that came just as the reading ended drops its plan too.
            readingCancellation.Token.ThrowIfCancellationRequested();

            _importReviewViewModel.Show(source, rootPath, plan);
            _isReviewWaiting = true;
            if (_sectionNavigator.CurrentSection == DesktopSection.Import)
                await OpenWaitingReviewAsync();

            return true;
        }
        catch (OperationCanceledException) when (readingCancellation.IsCancellationRequested)
        {
            // Cancelled by the user: the start shows again, as before the choice.
        }
        catch (Exception exception) when (exception is DirectoryNotFoundException or FileNotFoundException)
        {
            Problem = DisplayableText.Import.NotFound;
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            Problem = DisplayableText.Import.ReadFailed(source);
        }
        finally
        {
            _readingCancellation = null;
            OnPropertyChanged(nameof(IsCancellingReading));
            OnPropertyChanged(nameof(CanCancelReading));
            ReadingText = null;
            ReadingProgressText = null;
        }

        return false;
    }

    /// <summary>
    /// Open the review that was read while another section showed, for when the import's start shows; does nothing when there is none.
    /// </summary>
    public async Task OpenWaitingReviewAsync()
    {
        MainThreadGuard.ThrowIfNotOnMainThread();

        if (!_isReviewWaiting)
            return;

        _isReviewWaiting = false;
        await _navigationService.PushAsync<ImportReviewViewModel>();
    }

    // The download shows in the progress window; the review then opens as for any other import.
    private async Task ImportGameFilesAsync()
    {
        if (IsReading || _discovery.Api is not DiscoveredApi api)
            return;

        Problem = null;
        string directory;
        try
        {
            directory = await Task.Run(() => _gameFileImportService.DownloadAsync(api, CancellationToken.None));
        }
        catch (Exception exception) when (exception is HttpRequestException or TaskCanceledException or JsonException or ModServerRefusedException
            or IOException or UnauthorizedAccessException or InvalidDataException)
        {
            Problem = DisplayableText.Desktop.GameFilesDownloadFailed;
            return;
        }

        // A download no review shows, such as one whose reading was cancelled, ends at once: its files can be imported again, and its copy goes.
        bool isReviewShown = false;
        try
        {
            isReviewShown = await ImportAsync(new List<string> { directory });
        }
        finally
        {
            if (!isReviewShown)
                await Task.Run(() => _gameFileImportService.CancelReviewAsync(directory));
        }
    }

    private async Task DiscardGameFilesAsync()
    {
        if (_discovery.Api is not DiscoveredApi api)
            return;

        IReadOnlyList<GameFileImportFile> files = _gameFileImportService.ImportableFiles;
        bool discards = await _dialogService.ConfirmAsync(
            DisplayableText.Desktop.DiscardGameFilesTitle,
            DisplayableText.Desktop.DiscardGameFilesMessage(files.Count, DisplayableText.ModEditing.Size(files.Sum(file => file.Length))),
            DisplayableText.Desktop.DiscardGameFiles,
            DisplayableText.Desktop.DiscardGameFilesKeep);
        if (!discards)
            return;

        Problem = null;
        try
        {
            await _gameFileImportService.DiscardAsync(api);
        }
        catch (Exception exception) when (exception is HttpRequestException or TaskCanceledException or JsonException or ModServerRefusedException)
        {
            Problem = DisplayableText.Desktop.GameFilesDiscardFailed;
        }
    }

    private void CancelReading()
    {
        if (_readingCancellation is null)
            return;

        _readingCancellation.Cancel();
        OnPropertyChanged(nameof(IsCancellingReading));
        OnPropertyChanged(nameof(CanCancelReading));
    }

    // A report handed on after the reading ended is dropped, and so is one for a choice without bundles.
    private void ShowReadingProgress(ImportPlanningProgress progress)
    {
        if (IsReading && progress.BundleCount > 0)
            ReadingProgressText = DisplayableText.Import.ReadingBundles(progress.ReadBundleCount, progress.BundleCount);
    }

    // Which mods were not uploaded, and why, the kept failed uploads show (FailedUploadsChanged follows).
    // The previews created for the uploaded mods are on the mod server now; a failed upload keeps its own.
    private void ShowUploadResult(ModsUploaded upload)
    {
        int uploadedCount = upload.Results.Count(result => result.Outcome == ModUploadOutcome.Uploaded);

        UploadResult = DisplayableText.Import.Uploaded(uploadedCount, upload.Results.Count);
        IsUploadComplete = uploadedCount == upload.Results.Count;

        IEnumerable<string> createdPreviewQuery =
            from result in upload.Results
            where result.Outcome == ModUploadOutcome.Uploaded
            where result.Mod.ProposedMod.IsPreviewCreated
            select result.Mod.ProposedMod.PreviewImagePath!;

        foreach (string path in createdPreviewQuery)
            _createdPreviewStorage.Delete(path);
    }

    // Reads can follow each other closely (an upload starts, and its first mod fails); one after the other, the last wins.
    private async Task LoadFailedUploadsAsync()
    {
        await _failedUploadsLoadLock.WaitAsync();
        try
        {
            ShowFailedUploads(await _failedUploadService.GetFailedUploadsAsync());
        }
        finally
        {
            _failedUploadsLoadLock.Release();
        }
    }

    // A last upload that left mods behind says so only while some of them are kept: once all are forgotten there is nothing left to do about it.
    private void ShowFailedUploads(IReadOnlyList<FailedUpload> failedUploads)
    {
        IEnumerable<FailedUploadItem> query =
            from failedUpload in failedUploads
            select new FailedUploadItem(failedUpload, NotUploadedReasons.GetValueOrDefault(failedUpload.Outcome, DisplayableText.Import.NotUploadedFailed));

        FailedUploads = query.ToList();
        if (!IsUploadComplete && FailedUploads.Count == 0)
            UploadResult = null;
    }

    // The mods as they were reviewed, each with why its last upload failed; their review opens as a new one, without what an importer left out.
    private async Task CheckAgainAsync()
    {
        IReadOnlyList<FailedUpload> failedUploads = await _failedUploadService.CheckAgainAsync();
        if (failedUploads.Count == 0)
            return;

        IEnumerable<(ReviewedMod Mod, string LastFailure)> query =
            from failedUpload in failedUploads
            select (failedUpload.Restore(), NotUploadedReasons.GetValueOrDefault(failedUpload.Outcome, DisplayableText.Import.NotUploadedFailed));

        List<(ReviewedMod Mod, string LastFailure)> modsWithLastFailure = query.ToList();

        _importReviewViewModel.ShowAgain(DisplayableText.Import.CheckAgainSource, modsWithLastFailure);
        await _navigationService.PushAsync<ImportReviewViewModel>();
    }

    private void OnUnfinishedUploadsChanged(object? sender, PropertyChangedEventArgs eventArgs)
    {
        if (eventArgs.PropertyName == nameof(UnfinishedUploadsViewModel.HasUploads))
            OnPropertyChanged(nameof(HasLists));
    }

    // A preview created for the mod goes with it.
    private async Task ForgetAsync(FailedUploadItem failedUpload)
    {
        ProposedMod proposedMod = failedUpload.FailedUpload.ProposedMod;
        await _failedUploadService.ForgetAsync(proposedMod.Id);

        if (proposedMod.IsPreviewCreated)
            _createdPreviewStorage.Delete(proposedMod.PreviewImagePath!);
    }

    private async Task ImportChosenDirectoryAsync()
    {
        if (IsReading)
            return;

        string? path = await _pathPicker.ChooseDirectoryAsync();
        if (path is not null)
            await ImportAsync(new string[] { path });
    }

    private async Task ImportChosenFilesAsync()
    {
        if (IsReading)
            return;

        IReadOnlyList<string> paths = await _pathPicker.ChooseFilesAsync();
        if (paths.Count > 0)
            await ImportAsync(paths);
    }
}
