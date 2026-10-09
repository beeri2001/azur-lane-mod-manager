using AzurLaneModManager.DisplayedTexts;
using AzurLaneModManager.Mvvm;
using AzurLaneModManager.Ui.Theme;

namespace AzurLaneModManager.Progress.Ui;

/// <summary>
/// One job in the progress window: running, or finished and about to disappear.
/// </summary>
public sealed class ProgressEntry : ObservableObject
{
    private string _title;
    private string? _countText;
    private double _fraction;
    private bool _isFinished;
    private bool _isLeaving;

    public Guid OperationId { get; }

    /// <summary>
    /// When the entry was added to the window: only a new entry grows in, not one shown on a page that just opened.
    /// </summary>
    public DateTime AddedAt { get; }

    public string Title
    {
        get => _title;
        private set => SetProperty(ref _title, value);
    }

    /// <summary>
    /// How far the job is ("92 of 218 files"), or null when only the bar shows.
    /// </summary>
    public string? CountText
    {
        get => _countText;
        private set
        {
            if (SetProperty(ref _countText, value))
                OnPropertyChanged(nameof(HasCount));
        }
    }

    public bool HasCount => _countText is not null;

    /// <summary>
    /// How far the job is, from 0 to 1.
    /// </summary>
    public double Fraction
    {
        get => _fraction;
        private set => SetProperty(ref _fraction, value);
    }

    public bool IsFinished
    {
        get => _isFinished;
        private set
        {
            if (SetProperty(ref _isFinished, value))
                OnPropertyChanged(nameof(BarColor));
        }
    }

    public Color BarColor => _isFinished ? AppColors.StatusInstalled : AppColors.StatusPending;

    /// <summary>
    /// The entry is about to be removed: its view shrinks it away.
    /// </summary>
    public bool IsLeaving
    {
        get => _isLeaving;
        private set => SetProperty(ref _isLeaving, value);
    }

    public ProgressEntry(Guid operationId, string title)
    {
        OperationId = operationId;
        _title = title;

        AddedAt = DateTime.UtcNow;
    }

    /// <param name="title">What the job does.</param>
    /// <param name="countText">How far it is in words, or null when only the bar shows.</param>
    /// <param name="fraction">How far it is, from 0 to 1.</param>
    public void Update(string title, string? countText, double fraction)
    {
        Title = title;
        CountText = countText;
        Fraction = fraction;
    }

    /// <summary>
    /// The job ended: show it as done. The window does not know whether it succeeded; the page that started it says so.
    /// </summary>
    public void MarkFinished()
    {
        IsFinished = true;
        CountText = DisplayableText.Progress.Done;
        Fraction = 1;
    }

    public void MarkLeaving() =>
        IsLeaving = true;
}
