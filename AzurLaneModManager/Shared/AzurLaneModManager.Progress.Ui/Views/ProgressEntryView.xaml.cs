using AzurLaneModManager.Progress.Ui.ViewModels;
using AzurLaneModManager.Ui.Animations;
using AzurLaneModManager.Ui.Theme;

namespace AzurLaneModManager.Progress.Ui.Views;

/// <summary>
/// One job in the progress window, or only its bar in the minimised pill.
/// A new entry grows from no height to its full height, and an entry that leaves shrinks back to nothing, so the entries around it move smoothly instead of jumping.
/// Its bar glides to each new value.
/// </summary>
public partial class ProgressEntryView : ContentView
{
    // Only an entry younger than this grows in: one that was already there when a page opened just shows.
    private static readonly TimeSpan NewEntryAge = TimeSpan.FromSeconds(1);
    private static readonly Thickness DetailsSpacing = new Thickness(0, 0, 0, 10);
    private static readonly Thickness BarOnlySpacing = new Thickness(0, 0, 0, 6);

    private PropertyTweener<ProgressEntry>? _tweener;
    private bool _isWaitingToGrow;

    /// <summary>
    /// Whether the job's title and count show above its bar and what it works on below it (the default); the minimised pill shows only the bar.
    /// </summary>
    public bool ShowsDetails
    {
        get => DetailsGrid.IsVisible;
        set
        {
            DetailsGrid.IsVisible = value;
            DetailRow.IsVisible = value;
            EntryStack.Padding = value ? DetailsSpacing : BarOnlySpacing;
        }
    }

    public ProgressEntryView()
    {
        InitializeComponent();

        ClipGrid.SizeChanged += OnClipGridSizeChanged;
    }

    protected override void OnBindingContextChanged()
    {
        base.OnBindingContextChanged();

        _tweener?.Dispose();
        _tweener = null;
        if (BindingContext is not ProgressEntry entry)
            return;

        _tweener = new PropertyTweener<ProgressEntry>(entry, this)
            .When(progressEntry => progressEntry.IsLeaving, true, CreateShrink())
            .OnChange(progressEntry => progressEntry.Fraction, CreateBarGlide);

        // Starts with no height; it grows once its width is known, since its full height depends on it.
        if (DateTime.UtcNow - entry.AddedAt <= NewEntryAge)
        {
            _isWaitingToGrow = true;
            ClipGrid.HeightRequest = 0;
        }
    }

    private void OnClipGridSizeChanged(object? sender, EventArgs eventArgs)
    {
        if (!_isWaitingToGrow || ClipGrid.Width <= 0)
            return;

        _isWaitingToGrow = false;
        double fullHeight = EntryStack.Measure(ClipGrid.Width, double.PositiveInfinity).Height;
        new Tween(ClipGrid)
            .HeightTo(fullHeight)
            .Over(AppAnimations.Entry)
            .Ease(AppAnimations.Easing)
            .AfterFinish(LetHeightFollowContent)
            .Run();
    }

    private Tween CreateShrink() =>
        new Tween(ClipGrid)
            .HeightTo(0)
            .Over(AppAnimations.Entry)
            .Ease(AppAnimations.Easing);

    private Tween CreateBarGlide(double fraction) =>
        new Tween(Bar)
            .PropertyTo(_ => Bar.Progress, (_, progress) => Bar.Progress = progress, _ => fraction)
            .Over(AppAnimations.Bar)
            .Ease(AppAnimations.Easing)
            .Named("BarGlide");

    // From now on the entry takes the height its content needs, also when the content changes.
    private static void LetHeightFollowContent(View view) =>
        view.HeightRequest = -1;
}
