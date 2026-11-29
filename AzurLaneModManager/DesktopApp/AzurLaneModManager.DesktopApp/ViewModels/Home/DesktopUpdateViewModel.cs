using System.Windows.Input;
using AzurLaneModManager.ApiContract.Updates;
using AzurLaneModManager.ApiSearch.Discovery;
using AzurLaneModManager.DesktopApp.ApiIntegration.Updating;
using AzurLaneModManager.DisplayedTexts;
using AzurLaneModManager.Events;
using AzurLaneModManager.Mvvm;
using AzurLaneModManager.Progress;
using AzurLaneModManager.Ui.Services;
using AzurLaneModManager.Updates;

namespace AzurLaneModManager.DesktopApp.ViewModels.Home;

/// <summary>
/// The button and download progress on the update row in the settings.
/// With a newer version it updates the app and asks the mod server to update too; with an up-to-date app and an outdated mod server, it only asks the mod server.
/// What it asks and what it has to say stay in the row; only a real failure opens a dialog.
/// </summary>
public sealed class DesktopUpdateViewModel : ViewModelBase
{
    private static readonly IReadOnlyDictionary<DesktopUpdatePreparationOutcome, string> MessagesByOutcome = new Dictionary<DesktopUpdatePreparationOutcome, string>
    {
        [DesktopUpdatePreparationOutcome.NotInRelease] = DisplayableText.Updates.UpdateNotInRelease,
        [DesktopUpdatePreparationOutcome.NoNewerRelease] = DisplayableText.Updates.UpdateNoNewerRelease,
        [DesktopUpdatePreparationOutcome.ZipNotOffered] = DisplayableText.Updates.UpdateZipNotOffered,
        [DesktopUpdatePreparationOutcome.ZipNotReady] = DisplayableText.Updates.UpdateZipNotReady,
        [DesktopUpdatePreparationOutcome.AlreadyPreparing] = DisplayableText.Updates.UpdateAlreadyPreparing,
        [DesktopUpdatePreparationOutcome.NoRoom] = DisplayableText.Updates.UpdateNoRoom,
        [DesktopUpdatePreparationOutcome.ModServerFailed] = DisplayableText.Updates.UpdateModServerFailed,
        [DesktopUpdatePreparationOutcome.ZipNotTheListedFile] = DisplayableText.Updates.UpdateDamaged,
        [DesktopUpdatePreparationOutcome.ZipRefused] = DisplayableText.Updates.UpdateDamaged,
        [DesktopUpdatePreparationOutcome.SwapNotFinished] = DisplayableText.Updates.UpdateSwapNotFinished,
        [DesktopUpdatePreparationOutcome.CouldNotWrite] = DisplayableText.Updates.UpdateCouldNotWrite
    };

    // Nothing went wrong in these: the update cannot go on right now.
    private static readonly IReadOnlySet<DesktopUpdatePreparationOutcome> OutcomesShownInTheRow = new HashSet<DesktopUpdatePreparationOutcome>
    {
        DesktopUpdatePreparationOutcome.NotInRelease,
        DesktopUpdatePreparationOutcome.NoNewerRelease,
        DesktopUpdatePreparationOutcome.ZipNotOffered,
        DesktopUpdatePreparationOutcome.ZipNotReady,
        DesktopUpdatePreparationOutcome.AlreadyPreparing
    };

    private static readonly IReadOnlyDictionary<ModServerUpdateAnswer, string> MessagesByAnswer = new Dictionary<ModServerUpdateAnswer, string>
    {
        [ModServerUpdateAnswer.Updating] = DisplayableText.Updates.ModServerUpdating,
        [ModServerUpdateAnswer.NoNewerZip] = DisplayableText.Updates.ModServerNoNewerZip,
        [ModServerUpdateAnswer.CannotUpdateItself] = DisplayableText.Updates.ModServerCannotUpdateItself,
        [ModServerUpdateAnswer.Failed] = DisplayableText.Updates.ModServerUpdateFailed
    };

    private readonly DesktopUpdateService _updateService;
    private readonly UpdateCheckService _updateCheckService;
    private readonly IApiDiscovery _discovery;
    private readonly IDialogService _dialogService;
    private readonly IProgressService _progressService;
    private readonly ICommand _updateCommand;
    private readonly ICommand _updateModServerCommand;
    private readonly ICommand _cancelCommand;
    private readonly ICommand _acceptCommand;
    private CancellationTokenSource? _preparationCancellation;
    private TaskCompletionSource<bool>? _answer;
    private string? _note;
    private string? _warning;
    private bool _canDecline;
    private bool _isUpdating;
    private string? _actionText;
    private ICommand? _actionCommand;
    private bool _isDownloading;
    private double _downloadProgress;

    /// <summary>
    /// Says when the update started before this start did not go through.
    /// </summary>
    public ICommand ReportFinishedUpdateCommand { get; }

    /// <summary>
    /// Says no to what the row asks.
    /// </summary>
    public ICommand DeclineCommand { get; }

    /// <summary>
    /// A line in the row about how the update goes; null while there is none.
    /// </summary>
    public string? Note
    {
        get => _note;
        private set
        {
            if (SetProperty(ref _note, value))
                OnPropertyChanged(nameof(HasNote));
        }
    }

    public bool HasNote => _note is not null;

    /// <summary>
    /// A line in the row about why the update does not go on, or what going on means; null while there is none.
    /// </summary>
    public string? Warning
    {
        get => _warning;
        private set
        {
            if (SetProperty(ref _warning, value))
                OnPropertyChanged(nameof(HasWarning));
        }
    }

    public bool HasWarning => _warning is not null;

    /// <summary>
    /// Whether the row asks something, which shows the button of <see cref="DeclineCommand"/>.
    /// </summary>
    public bool CanDecline
    {
        get => _canDecline;
        private set => SetProperty(ref _canDecline, value);
    }

    /// <summary>
    /// The text of the button; null while there is no button.
    /// </summary>
    public string? ActionText
    {
        get => _actionText;
        private set
        {
            if (SetProperty(ref _actionText, value))
                OnPropertyChanged(nameof(HasAction));
        }
    }

    public bool HasAction => _actionText is not null;

    /// <summary>
    /// What the button runs.
    /// </summary>
    public ICommand? ActionCommand
    {
        get => _actionCommand;
        private set => SetProperty(ref _actionCommand, value);
    }

    public bool IsDownloading
    {
        get => _isDownloading;
        private set => SetProperty(ref _isDownloading, value);
    }

    /// <summary>
    /// How far the download is, from 0 to 1.
    /// </summary>
    public double DownloadProgress
    {
        get => _downloadProgress;
        private set => SetProperty(ref _downloadProgress, value);
    }

    public DesktopUpdateViewModel(
        DesktopUpdateService updateService,
        UpdateCheckService updateCheckService,
        IApiDiscovery discovery,
        IDialogService dialogService,
        IProgressService progressService,
        IEventBus eventBus,
        IErrorReporter errorReporter,
        ICommandFailureHandler commandFailureHandler)
        : base(errorReporter, commandFailureHandler)
    {
        _updateService = updateService;
        _updateCheckService = updateCheckService;
        _discovery = discovery;
        _dialogService = dialogService;
        _progressService = progressService;

        _updateCommand = CreateAsyncCommand(DisplayableText.Actions.Updates.UpdateApp, UpdateAsync);
        _updateModServerCommand = CreateAsyncCommand(DisplayableText.Actions.Updates.UpdateModServer, UpdateModServerAsync);
        _cancelCommand = CreateCommand(DisplayableText.Actions.Updates.CancelUpdate, CancelPreparation);
        _acceptCommand = CreateCommand(DisplayableText.Actions.Updates.AcceptUpdateStep, () => Answer(true));
        DeclineCommand = CreateCommand(DisplayableText.Actions.Updates.DeclineUpdateStep, () => Answer(false));
        ReportFinishedUpdateCommand = CreateAsyncCommand(DisplayableText.Actions.Updates.ReportFinishedUpdate, ReportFinishedUpdateAsync);

        // The view model lives as long as the app, so the subscription is never removed.
        eventBus.Subscribe<UpdateStatusChanged>(_ => OnUpdateStatusChanged(), EventDelivery.OnMainThread);
        ShowOffer();
    }

    // What the row said was about the status before this one.
    private void OnUpdateStatusChanged()
    {
        if (_isUpdating)
            return;

        ClearMessages();
        ShowOffer();
    }

    private void ClearMessages()
    {
        Note = null;
        Warning = null;
    }

    private void Answer(bool isAccepted) =>
        _answer?.TrySetResult(isAccepted);

    // The row's lines say what is asked; the update waits here until a button answers.
    private async Task<bool> AskAsync(string acceptText)
    {
        TaskCompletionSource<bool> answer = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
        _answer = answer;
        ShowAction(acceptText, _acceptCommand);
        CanDecline = true;

        bool isAccepted = await answer.Task;

        _answer = null;
        CanDecline = false;
        HideAction();
        ClearMessages();

        return isAccepted;
    }

    private void ShowOffer()
    {
        if (_isUpdating)
            return;

        // Without the release's zip on the mod server, the row only links to the release page.
        UpdateStatus status = _updateCheckService.Status;
        bool isZipOffered = status.OfferedFileKinds.Contains(ReleaseFileKinds.DesktopAndApiWindowsX64);
        if (status.State == UpdateState.NewerVersion && _updateService.CanUpdate && isZipOffered)
            ShowAction(DisplayableText.Updates.Update, _updateCommand);
        else if (status.State == UpdateState.UpToDate && status.IsModServerOutdated && isZipOffered)
            ShowAction(DisplayableText.Updates.UpdateModServer, _updateModServerCommand);
        else
            HideAction();
    }

    private void ShowAction(string text, ICommand command)
    {
        ActionCommand = command;
        ActionText = text;
        IsDownloading = false;
        DownloadProgress = 0;
    }

    private void HideAction()
    {
        ActionText = null;
        ActionCommand = null;
        IsDownloading = false;
        DownloadProgress = 0;
    }

    private void CancelPreparation() =>
        _preparationCancellation?.Cancel();

    // A prepared update that does not start is deleted, also after a cancelled download; the app ends only once the new launcher runs.
    private async Task UpdateAsync()
    {
        ClearMessages();
        if (_discovery.AnsweringApi is not DiscoveredApi api)
        {
            Warning = DisplayableText.Updates.UpdateNoModServer;
            return;
        }

        if (RefuseWhileWorkRuns())
            return;

        using CancellationTokenSource cancellation = new CancellationTokenSource();
        _preparationCancellation = cancellation;
        _isUpdating = true;
        ShowDownloadProgress(0);

        bool isStarted = false;
        try
        {
            isStarted = await PrepareAndStartAsync(api, cancellation.Token);
        }
        catch (OperationCanceledException) when (cancellation.IsCancellationRequested)
        {
        }
        finally
        {
            _preparationCancellation = null;
            if (!isStarted)
            {
                await Task.Run(_updateService.DiscardPreparation);
                _isUpdating = false;
                ShowOffer();
            }
        }

        if (isStarted)
            Application.Current?.Quit();
    }

    private async Task<bool> PrepareAndStartAsync(DiscoveredApi api, CancellationToken cancellationToken)
    {
        Progress<int> progress = new Progress<int>(ShowDownloadProgress);
        DesktopUpdatePreparation preparation = await _updateService.PrepareAsync(api, progress, cancellationToken);
        cancellationToken.ThrowIfCancellationRequested();
        _preparationCancellation = null;
        HideAction();

        if (preparation.Outcome != DesktopUpdatePreparationOutcome.Ready)
        {
            await ShowStoppedAsync(preparation.Outcome);
            return false;
        }

        Note = DisplayableText.Updates.ConfirmUpdateMessage;
        if (!await AskAsync(DisplayableText.Updates.RestartToUpdate))
            return false;

        // Work can have started during the download.
        if (RefuseWhileWorkRuns())
            return false;

        ModServerUpdateAnswer answer = await _updateService.AskModServerToUpdateAsync(api, cancellationToken);
        if (preparation.MayStopMatchingModServer(answer) && !await ConfirmModServerStaysBehindAsync())
            return false;

        if (_updateService.TryStartUpdate(preparation))
            return true;

        await ShowUpdateFailedAsync(DisplayableText.Updates.UpdateCouldNotStart);

        return false;
    }

    private async Task ShowStoppedAsync(DesktopUpdatePreparationOutcome outcome)
    {
        if (OutcomesShownInTheRow.Contains(outcome))
            Warning = MessagesByOutcome[outcome];
        else
            await ShowUpdateFailedAsync(MessagesByOutcome[outcome]);
    }

    private Task<bool> ConfirmModServerStaysBehindAsync()
    {
        Warning = DisplayableText.Updates.ModServerNotUpdatedMessage;

        return AskAsync(DisplayableText.Updates.UpdateAnyway);
    }

    // A percentage can still arrive after the download ended, when there is nothing left to cancel.
    private void ShowDownloadProgress(int percentage)
    {
        if (_preparationCancellation is null)
            return;

        ActionCommand = _cancelCommand;
        ActionText = DisplayableText.Common.Cancel;
        IsDownloading = true;
        DownloadProgress = percentage / 100d;
    }

    private async Task UpdateModServerAsync()
    {
        ClearMessages();
        if (_discovery.AnsweringApi is not DiscoveredApi api)
        {
            Warning = DisplayableText.Updates.UpdateNoModServer;
            return;
        }

        if (RefuseWhileWorkRuns())
            return;

        ModServerUpdateAnswer answer = await _updateService.AskModServerToUpdateAsync(api, CancellationToken.None);
        if (answer == ModServerUpdateAnswer.Failed)
            await ShowUpdateFailedAsync(MessagesByAnswer[answer]);
        else if (answer == ModServerUpdateAnswer.Updating)
            Note = MessagesByAnswer[answer];
        else
            Warning = MessagesByAnswer[answer];
    }

    // An update restarts the app and the mod server, which would cut off an upload, edit or export.
    private bool RefuseWhileWorkRuns()
    {
        if (_progressService.GetOperations().Count == 0)
            return false;

        Warning = DisplayableText.Updates.UpdateWorkRunning;

        return true;
    }

    private async Task ReportFinishedUpdateAsync()
    {
        if (_updateService.TakeFinishedUpdate() == FinishedDesktopUpdate.Failed)
            await ShowUpdateFailedAsync(DisplayableText.Updates.UpdateDidNotFinish);
    }

    private Task ShowUpdateFailedAsync(string message) =>
        _dialogService.AlertAsync(DisplayableText.Updates.UpdateFailedTitle, message, DisplayableText.Common.Ok);
}
