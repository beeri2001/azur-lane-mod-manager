using System.Windows.Input;
using AzurLaneModManager.ApiContract.Updates;
using AzurLaneModManager.ApiSearch.Discovery;
using AzurLaneModManager.DisplayedTexts;
using AzurLaneModManager.Events;
using AzurLaneModManager.MobileApp.Services;
using AzurLaneModManager.MobileApp.Updating;
using AzurLaneModManager.Mvvm;
using AzurLaneModManager.Progress;
using AzurLaneModManager.Ui.Services;
using AzurLaneModManager.Updates;

namespace AzurLaneModManager.MobileApp.ViewModels;

/// <summary>
/// The button and download progress on the update row in the settings.
/// What it has to say stays in the row; only a real failure opens a dialog.
/// </summary>
public sealed class MobileUpdateViewModel : ViewModelBase
{
    private static readonly IReadOnlyDictionary<MobileUpdatePreparationOutcome, string> MessagesByOutcome = new Dictionary<MobileUpdatePreparationOutcome, string>
    {
        [MobileUpdatePreparationOutcome.NoNewerRelease] = DisplayableText.Updates.UpdateNoNewerRelease,
        [MobileUpdatePreparationOutcome.ApkNotOffered] = DisplayableText.Updates.UpdateZipNotOffered,
        [MobileUpdatePreparationOutcome.ApkNotReady] = DisplayableText.Updates.UpdateZipNotReady,
        [MobileUpdatePreparationOutcome.AlreadyPreparing] = DisplayableText.Updates.UpdateAlreadyPreparing,
        [MobileUpdatePreparationOutcome.SignedWithAnotherKey] = DisplayableText.Updates.UpdateSignedWithAnotherKey,
        [MobileUpdatePreparationOutcome.ModServerFailed] = DisplayableText.Updates.UpdateModServerFailed,
        [MobileUpdatePreparationOutcome.ApkNotTheListedFile] = DisplayableText.Updates.UpdateDamaged,
        [MobileUpdatePreparationOutcome.CouldNotWrite] = DisplayableText.Updates.UpdateCouldNotWrite
    };

    // Nothing went wrong in these: the update cannot go on right now.
    private static readonly IReadOnlySet<MobileUpdatePreparationOutcome> OutcomesShownInTheRow = new HashSet<MobileUpdatePreparationOutcome>
    {
        MobileUpdatePreparationOutcome.NoNewerRelease,
        MobileUpdatePreparationOutcome.ApkNotOffered,
        MobileUpdatePreparationOutcome.ApkNotReady,
        MobileUpdatePreparationOutcome.AlreadyPreparing,
        MobileUpdatePreparationOutcome.SignedWithAnotherKey
    };

    private readonly MobileUpdateService _updateService;
    private readonly UpdateCheckService _updateCheckService;
    private readonly IApiDiscovery _discovery;
    private readonly IDialogService _dialogService;
    private readonly IProgressService _progressService;
    private readonly ICommand _updateCommand;
    private readonly ICommand _cancelCommand;
    private CancellationTokenSource? _preparationCancellation;
    private string? _note;
    private string? _warning;
    private bool _isUpdating;
    private bool _hasReportedFinishedUpdate;
    private string? _actionText;
    private ICommand? _actionCommand;
    private bool _isDownloading;
    private double _downloadProgress;

    /// <summary>
    /// Says when the update started before this start did not go through.
    /// </summary>
    public ICommand ReportFinishedUpdateCommand { get; }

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
    /// A line in the row about why the update does not go on; null while there is none.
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

    public MobileUpdateViewModel(
        MobileUpdateService updateService,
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
        _cancelCommand = CreateCommand(DisplayableText.Actions.Updates.CancelUpdate, CancelPreparation);
        ReportFinishedUpdateCommand = CreateAsyncCommand(DisplayableText.Actions.Updates.ReportFinishedUpdate, ReportFinishedUpdateAsync);

        // The view model lives as long as the app, so the subscriptions are never removed.
        eventBus.Subscribe<UpdateStatusChanged>(_ => OnUpdateStatusChanged(), EventDelivery.OnMainThread);
        eventBus.Subscribe<ApkInstallStopped>(_ => OnInstallStopped(), EventDelivery.OnMainThread);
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

    // The user said no to Android's installer, or it failed: the downloaded APK stays for the next try.
    private void OnInstallStopped()
    {
        _isUpdating = false;
        ClearMessages();
        Warning = DisplayableText.Updates.UpdateInstallStopped;
        ShowOffer();
    }

    private void ClearMessages()
    {
        Note = null;
        Warning = null;
    }

    private void ShowOffer()
    {
        if (_isUpdating)
            return;

        // Without the release's APK on the mod server, the row only links to the release page.
        UpdateStatus status = _updateCheckService.Status;
        if (status.State == UpdateState.NewerVersion && status.OfferedFileKinds.Contains(ReleaseFileKinds.AndroidArm64AndX64))
            ShowAction(DisplayableText.Updates.Update, _updateCommand);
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

    // A download the user cancelled is deleted; one that was cut off stays, so the next try continues it.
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
            await Task.Run(_updateService.DiscardPreparation);
        }
        finally
        {
            _preparationCancellation = null;
            if (!isStarted)
            {
                _isUpdating = false;
                ShowOffer();
            }
        }
    }

    private async Task<bool> PrepareAndStartAsync(DiscoveredApi api, CancellationToken cancellationToken)
    {
        Progress<int> progress = new Progress<int>(ShowDownloadProgress);
        MobileUpdatePreparation preparation = await _updateService.PrepareAsync(api, progress, cancellationToken);
        cancellationToken.ThrowIfCancellationRequested();
        _preparationCancellation = null;
        HideAction();

        if (preparation.Outcome != MobileUpdatePreparationOutcome.Ready)
        {
            await ShowStoppedAsync(preparation.Outcome);
            return false;
        }

        // Work can have started during the download.
        if (RefuseWhileWorkRuns())
            return false;

        if (!await _updateService.TryStartInstallAsync(preparation, CancellationToken.None))
        {
            await ShowUpdateFailedAsync(DisplayableText.Updates.UpdateCouldNotStart);
            return false;
        }

        Note = DisplayableText.Updates.UpdateConfirmInstall;

        return true;
    }

    private async Task ShowStoppedAsync(MobileUpdatePreparationOutcome outcome)
    {
        if (OutcomesShownInTheRow.Contains(outcome))
            Warning = MessagesByOutcome[outcome];
        else
            await ShowUpdateFailedAsync(MessagesByOutcome[outcome]);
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

    // Android stops the app for the install, which would cut off a sync or an install of mods.
    private bool RefuseWhileWorkRuns()
    {
        if (_progressService.GetOperations().Count == 0)
            return false;

        Warning = DisplayableText.Updates.UpdateWorkRunningOnPhone;

        return true;
    }

    // The home page appears again after every page on top of it, also during an update this start began.
    private async Task ReportFinishedUpdateAsync()
    {
        if (_hasReportedFinishedUpdate)
            return;

        _hasReportedFinishedUpdate = true;
        if (_updateService.TakeFinishedUpdate() == FinishedMobileUpdate.Failed)
            await ShowUpdateFailedAsync(DisplayableText.Updates.UpdateDidNotFinish);
    }

    private Task ShowUpdateFailedAsync(string message) =>
        _dialogService.AlertAsync(DisplayableText.Updates.UpdateFailedTitle, message, DisplayableText.Common.Ok);
}
