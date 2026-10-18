using System.Windows.Input;
using AzurLaneModManager.DesktopApp.ApiIntegration.Uploading;
using AzurLaneModManager.DesktopApp.Navigation;
using AzurLaneModManager.DesktopApp.Services;
using AzurLaneModManager.DisplayedTexts;
using AzurLaneModManager.Events;
using AzurLaneModManager.Importing.Models.Planning;
using AzurLaneModManager.Importing.Planning;
using AzurLaneModManager.Mvvm;
using AzurLaneModManager.Ui;
using AzurLaneModManager.Ui.Services;
using AzurLaneModManager.Ui.Theme;

namespace AzurLaneModManager.DesktopApp.ViewModels;

/// <summary>
/// The import's start: the user chooses a directory or a file (or drops one on the page), the importer reads it, and the
/// review of the mods it proposes opens. Once an upload of reviewed mods ends, the start says how it went; under it are
/// the uploads the mod server holds unfinished, to drop.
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
    private readonly PathPicker _pathPicker;
    private readonly INavigationService _navigationService;
    private readonly ImportReviewViewModel _importReviewViewModel;
    private readonly SectionNavigator _sectionNavigator;
    private string? _readingText;
    private string? _problem;
    // A review that was ready while another section showed; it opens when the import shows again.
    private bool _isReviewWaiting;
    private string? _uploadResult;
    private bool _isUploadComplete;
    private IReadOnlyList<string> _notUploadedLines = [];

    /// <summary>
    /// What is being read, while the importer reads it; null otherwise. Nothing else can be chosen meanwhile.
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
    /// The mods the last upload did not upload, each with why.
    /// </summary>
    public IReadOnlyList<string> NotUploadedLines
    {
        get => _notUploadedLines;
        private set => SetProperty(ref _notUploadedLines, value);
    }

    /// <summary>
    /// The uploads the mod server holds unfinished, listed under the drop area.
    /// </summary>
    public UnfinishedUploadsViewModel UnfinishedUploads { get; }

    public ICommand ChooseDirectoryCommand { get; }

    public ICommand ChooseFileCommand { get; }

    /// <summary>
    /// <see cref="OpenWaitingReviewAsync"/>, for when the import's start shows.
    /// </summary>
    public ICommand OpenWaitingReviewCommand { get; }

    public ImportViewModel(
        ImportPlanner importPlanner,
        PathPicker pathPicker,
        INavigationService navigationService,
        ImportReviewViewModel importReviewViewModel,
        SectionNavigator sectionNavigator,
        UnfinishedUploadsViewModel unfinishedUploads,
        IEventBus eventBus,
        IErrorReporter errorReporter,
        ICommandFailureHandler commandFailureHandler)
        : base(errorReporter, commandFailureHandler)
    {
        _importPlanner = importPlanner;
        _pathPicker = pathPicker;
        _navigationService = navigationService;
        _importReviewViewModel = importReviewViewModel;
        _sectionNavigator = sectionNavigator;
        UnfinishedUploads = unfinishedUploads;

        ChooseDirectoryCommand = CreateAsyncCommand("Choosing a directory to import", () => ImportChosenAsync(_pathPicker.ChooseDirectoryAsync));
        ChooseFileCommand = CreateAsyncCommand("Choosing a file to import", () => ImportChosenAsync(_pathPicker.ChooseFileAsync));
        OpenWaitingReviewCommand = CreateAsyncCommand("Opening the import review", OpenWaitingReviewAsync);

        // The view model lives as long as the app, so the subscription is never removed.
        eventBus.Subscribe<ModsUploaded>(ShowUploadResult, EventDelivery.OnMainThread);
    }

    /// <summary>
    /// Read the directory or file at <paramref name="path"/> and open the review of what it holds; when another section
    /// shows by the time it is read, the review opens once the import shows again (<see cref="OpenWaitingReviewAsync"/>).
    /// Does nothing while something else is being read.
    /// </summary>
    public async Task ImportAsync(string path)
    {
        MainThreadGuard.ThrowIfNotOnMainThread();

        if (IsReading)
            return;

        ReadingText = DisplayableText.Import.Reading(path);
        Problem = null;
        try
        {
            ImportPlan plan = await Task.Run(() => _importPlanner.Plan(path));

            _importReviewViewModel.Show(path, plan);
            _isReviewWaiting = true;
            if (_sectionNavigator.CurrentSection == DesktopSection.Import)
                await OpenWaitingReviewAsync();
        }
        catch (Exception exception) when (exception is DirectoryNotFoundException or FileNotFoundException)
        {
            Problem = DisplayableText.Import.NotFound;
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            Problem = DisplayableText.Import.ReadFailed(path);
        }
        finally
        {
            ReadingText = null;
        }
    }

    /// <summary>
    /// Open the review that was read while another section showed, for when the import's start shows; does nothing when
    /// there is none.
    /// </summary>
    public async Task OpenWaitingReviewAsync()
    {
        MainThreadGuard.ThrowIfNotOnMainThread();

        if (!_isReviewWaiting)
            return;

        _isReviewWaiting = false;
        await _navigationService.PushAsync<ImportReviewViewModel>();
    }

    private void ShowUploadResult(ModsUploaded upload)
    {
        IEnumerable<string> notUploadedQuery =
            from result in upload.Results
            where result.Outcome != ModUploadOutcome.Uploaded
            select DisplayableText.Import.NotUploaded(result.Mod.Draft.Name, NotUploadedReasons.GetValueOrDefault(result.Outcome, DisplayableText.Import.NotUploadedFailed));

        List<string> notUploadedLines = notUploadedQuery.ToList();
        int uploadedCount = upload.Results.Count - notUploadedLines.Count;

        UploadResult = DisplayableText.Import.Uploaded(uploadedCount, upload.Results.Count);
        IsUploadComplete = notUploadedLines.Count == 0;
        NotUploadedLines = notUploadedLines;
    }

    private async Task ImportChosenAsync(Func<Task<string?>> choosePathAsync)
    {
        if (IsReading)
            return;

        string? path = await choosePathAsync();
        if (path is not null)
            await ImportAsync(path);
    }
}
