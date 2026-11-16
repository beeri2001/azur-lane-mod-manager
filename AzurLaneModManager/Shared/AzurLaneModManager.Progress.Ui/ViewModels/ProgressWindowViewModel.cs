using System.Collections.ObjectModel;
using System.Windows.Input;
using AzurLaneModManager.DisplayedTexts;
using AzurLaneModManager.Events;
using AzurLaneModManager.Mvvm;
using AzurLaneModManager.Progress.Snapshots;
using AzurLaneModManager.Ui.Theme;

namespace AzurLaneModManager.Progress.Ui.ViewModels;

/// <summary>
/// The floating progress window that every page shows: the running jobs from the <see cref="IProgressService"/>, one entry each.
/// It appears by itself when a job starts and can be minimised to a small pill, which a new job leaves minimised.
/// A job that ended shows as done for a moment before its entry leaves.
/// </summary>
public sealed class ProgressWindowViewModel : ViewModelBase
{
    private static readonly TimeSpan FinishedEntryLifetime = TimeSpan.FromSeconds(2);
    // An entry is removed once its view has shrunk it away, with a little to spare.
    private static readonly TimeSpan EntryLeaveLength = AppAnimations.Entry + TimeSpan.FromMilliseconds(100);

    private readonly IProgressService _progressService;
    private readonly IProgressTexts _progressTexts;
    private readonly ProgressRefreshThrottle _progressRefreshThrottle;
    private bool _isMinimised;

    public ObservableCollection<ProgressEntry> Entries { get; } = new ObservableCollection<ProgressEntry>();

    /// <summary>
    /// Whether the window shows: there is a job to show and the window is not minimised.
    /// </summary>
    public bool IsWindowShown => Entries.Count > 0 && !_isMinimised;

    /// <summary>
    /// Whether the minimised pill shows instead of the window.
    /// </summary>
    public bool IsPillShown => Entries.Count > 0 && _isMinimised;

    public ICommand ExpandCommand { get; }

    public ICommand MinimiseCommand { get; }

    public ProgressWindowViewModel(
        IProgressService progressService,
        IProgressTexts progressTexts,
        IEventBus eventBus,
        IErrorReporter errorReporter,
        ICommandFailureHandler commandFailureHandler) : base(errorReporter, commandFailureHandler)
    {
        _progressService = progressService;
        _progressTexts = progressTexts;

        ExpandCommand = CreateCommand(DisplayableText.Actions.Progress.OpenWindow, Expand);
        MinimiseCommand = CreateCommand(DisplayableText.Actions.Progress.MinimiseWindow, Minimise);
        // The view model lives as long as the app, like its subscriptions, so the throttle is never disposed.
        _progressRefreshThrottle = new ProgressRefreshThrottle(eventBus, MainThread.BeginInvokeOnMainThread, Refresh, exception => errorReporter.Report(exception, "Showing the progress"));
        eventBus.Subscribe<ProgressChanged>(OnProgressChanged, EventDelivery.OnMainThread);
    }

    private void Expand() =>
        SetMinimised(false);

    private void Minimise() =>
        SetMinimised(true);

    private void SetMinimised(bool isMinimised)
    {
        if (_isMinimised == isMinimised)
            return;

        _isMinimised = isMinimised;
        OnVisibilityChanged();
    }

    // Shows the running jobs; a job that ended is finished by its end event instead (see OnProgressChanged).
    private void Refresh()
    {
        foreach (ProgressSnapshot operation in _progressService.GetOperations())
            ShowOperation(operation);

        OnVisibilityChanged();
    }

    // The end of a job comes with its last snapshot, which the service no longer lists: the entry shows how far the job got (a step finished just before the end may
    //  not have been refreshed yet), then finishes.
    // A job that ended before the window showed it gets no entry.
    private void OnProgressChanged(ProgressChanged progressChanged)
    {
        if (progressChanged.FinalSnapshot is not ProgressSnapshot finalSnapshot)
            return;

        ProgressEntry? entry = Entries.FirstOrDefault(existingEntry => existingEntry.OperationId == progressChanged.OperationId);
        if (entry is null || entry.IsFinished)
            return;

        ShowOperation(finalSnapshot);
        FinishEntry(entry);
        OnVisibilityChanged();
    }

    private void ShowOperation(ProgressSnapshot operation)
    {
        string title = _progressTexts.DescribeOperation(operation);
        ProgressEntry? entry = Entries.FirstOrDefault(existingEntry => existingEntry.OperationId == operation.OperationId);
        if (entry is null)
        {
            entry = new ProgressEntry(operation.OperationId, title);
            Entries.Add(entry);
        }

        double fraction = operation.TotalCount == 0 ? 0 : (double)operation.DoneCount / operation.TotalCount;
        entry.Update(title, _progressTexts.DescribeCount(operation), _progressTexts.DescribeDetail(operation), fraction);
    }

    // Done for a moment, then the entry leaves: its view shrinks it, and only then is it removed.
    private void FinishEntry(ProgressEntry entry)
    {
        entry.MarkFinished();

        IDispatcher? dispatcher = Application.Current?.Dispatcher;
        if (dispatcher is null)
        {
            RemoveEntry();
            return;
        }

        dispatcher.StartTimer(FinishedEntryLifetime, LetEntryLeave);

        bool LetEntryLeave()
        {
            entry.MarkLeaving();
            dispatcher.StartTimer(EntryLeaveLength, RemoveEntryOnce);

            return false;
        }

        bool RemoveEntryOnce()
        {
            RemoveEntry();

            return false;
        }

        void RemoveEntry()
        {
            Entries.Remove(entry);
            OnVisibilityChanged();
        }
    }

    // The one that hides is reported first, so the one that shows can wait for it to slide out.
    private void OnVisibilityChanged()
    {
        if (IsWindowShown)
        {
            OnPropertyChanged(nameof(IsPillShown));
            OnPropertyChanged(nameof(IsWindowShown));
            return;
        }

        OnPropertyChanged(nameof(IsWindowShown));
        OnPropertyChanged(nameof(IsPillShown));
    }
}
