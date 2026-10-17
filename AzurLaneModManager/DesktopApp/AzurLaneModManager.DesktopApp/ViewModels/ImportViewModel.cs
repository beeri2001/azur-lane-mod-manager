using System.Windows.Input;
using AzurLaneModManager.DesktopApp.Navigation;
using AzurLaneModManager.DesktopApp.Services;
using AzurLaneModManager.DisplayedTexts;
using AzurLaneModManager.Importing.Models.Planning;
using AzurLaneModManager.Importing.Planning;
using AzurLaneModManager.Mvvm;
using AzurLaneModManager.Ui;
using AzurLaneModManager.Ui.Services;

namespace AzurLaneModManager.DesktopApp.ViewModels;

/// <summary>
/// The import's start: the user chooses a directory or a file (or drops one on the page), the importer reads it, and the
/// review of the mods it proposes opens.
/// </summary>
public sealed class ImportViewModel : ViewModelBase
{
    private readonly ImportPlanner _importPlanner;
    private readonly PathPicker _pathPicker;
    private readonly INavigationService _navigationService;
    private readonly ImportReviewViewModel _importReviewViewModel;
    private readonly SectionNavigator _sectionNavigator;
    private string? _readingText;
    private string? _problem;
    // A review that was ready while another section showed; it opens when the import shows again.
    private bool _isReviewWaiting;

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
        IErrorReporter errorReporter,
        ICommandFailureHandler commandFailureHandler)
        : base(errorReporter, commandFailureHandler)
    {
        _importPlanner = importPlanner;
        _pathPicker = pathPicker;
        _navigationService = navigationService;
        _importReviewViewModel = importReviewViewModel;
        _sectionNavigator = sectionNavigator;

        ChooseDirectoryCommand = CreateAsyncCommand("Choosing a directory to import", () => ImportChosenAsync(_pathPicker.ChooseDirectoryAsync));
        ChooseFileCommand = CreateAsyncCommand("Choosing a file to import", () => ImportChosenAsync(_pathPicker.ChooseFileAsync));
        OpenWaitingReviewCommand = CreateAsyncCommand("Opening the import review", OpenWaitingReviewAsync);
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

    private async Task ImportChosenAsync(Func<Task<string?>> choosePathAsync)
    {
        if (IsReading)
            return;

        string? path = await choosePathAsync();
        if (path is not null)
            await ImportAsync(path);
    }
}
