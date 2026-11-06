using System.Runtime.CompilerServices;

namespace AzurLaneModManager.Ui.Animations;

/// <summary>
/// An animation of one view, built fluently: the properties it moves and their targets, how long it takes, its easing, what happens just before it starts and after
///  it finished, and optionally another tween it waits for.
/// <see cref="Run"/> animates from where the view is now; <see cref="Complete"/> jumps to the end at once.
/// The tween asked for last wins: running a tween replaces the one with the same name on the same view (see <see cref="Named"/>), also one that is still waiting,
///  so a quick change of mind continues from where the view is.
/// </summary>
public sealed class Tween
{
    private const string DefaultAnimationName = "Tween";
    private static readonly TimeSpan DefaultLength = TimeSpan.FromMilliseconds(250);

    // Per view and animation name, the tween that was asked for last: a waiting tween only starts if it still is.
    private static readonly ConditionalWeakTable<View, Dictionary<string, Tween>> LatestTweens =
        new ConditionalWeakTable<View, Dictionary<string, Tween>>();

    private readonly View _target;
    private readonly List<TweenedProperty> _properties = new List<TweenedProperty>();
    private readonly List<Action<View>> _beforeStartActions = new List<Action<View>>();
    private readonly List<Action<View>> _afterFinishActions = new List<Action<View>>();
    private TimeSpan _length = DefaultLength;
    private Easing _easing = Easing.Linear;
    private string _animationName = DefaultAnimationName;
    private Tween? _previous;

    /// <summary>
    /// Raised when a run of the tween ends: it reached its end, or another tween replaced it.
    /// </summary>
    public event EventHandler? Ended;

    /// <summary>
    /// Whether the tween is animating right now (not while it waits for <see cref="After"/>).
    /// </summary>
    public bool IsRunning { get; private set; }

    public Tween(View target)
    {
        _target = target;
    }

    public Tween TranslateXTo(double translation) =>
        TranslateXTo(_ => translation);

    /// <param name="translation">The target, worked out when the tween starts (for example from the view's size).</param>
    public Tween TranslateXTo(Func<View, double> translation) =>
        PropertyTo(view => view.TranslationX, (view, value) => view.TranslationX = value, translation);

    public Tween TranslateYTo(double translation) =>
        TranslateYTo(_ => translation);

    /// <param name="translation">The target, worked out when the tween starts (for example from the view's size).</param>
    public Tween TranslateYTo(Func<View, double> translation) =>
        PropertyTo(view => view.TranslationY, (view, value) => view.TranslationY = value, translation);

    public Tween OpacityTo(double opacity) =>
        PropertyTo(view => view.Opacity, (view, value) => view.Opacity = value, _ => opacity);

    public Tween ScaleTo(double scale) =>
        PropertyTo(view => view.Scale, (view, value) => view.Scale = value, _ => scale);

    /// <summary>
    /// Change the view's height, starting from the height it has now.
    /// Sets <see cref="VisualElement.HeightRequest"/>.
    /// </summary>
    public Tween HeightTo(double height) =>
        PropertyTo(view => view.Height, (view, value) => view.HeightRequest = value, _ => height);

    /// <summary>
    /// Move any number of the view: <paramref name="get"/> reads where it is now, <paramref name="set"/> changes it, and <paramref name="target"/> says where it goes,
    ///  worked out when the tween starts.
    /// </summary>
    public Tween PropertyTo(Func<View, double> get, Action<View, double> set, Func<View, double> target)
    {
        _properties.Add(new TweenedProperty(get, set, target));
        return this;
    }

    public Tween Over(TimeSpan length)
    {
        _length = length;
        return this;
    }

    public Tween Ease(Easing easing)
    {
        _easing = easing;
        return this;
    }

    /// <summary>
    /// The name of the animation on the view.
    /// Tweens with the same name replace each other; give a tween its own name when it should run alongside another tween of the same view.
    /// </summary>
    public Tween Named(string animationName)
    {
        _animationName = animationName;
        return this;
    }

    /// <summary>
    /// Wait for <paramref name="previous"/> when it is running, and start once it ended; for example a window that slides in only after another one slid out.
    /// When <paramref name="previous"/> is not running, the tween starts at once.
    /// </summary>
    public Tween After(Tween previous)
    {
        _previous = previous;
        return this;
    }

    /// <summary>
    /// Something to do just before the tween starts, such as making the view visible.
    /// </summary>
    public Tween BeforeStart(Action<View> action)
    {
        _beforeStartActions.Add(action);
        return this;
    }

    /// <summary>
    /// Something to do once the tween reached its end, such as hiding the view.
    /// Not done when the tween is replaced before it reached its end.
    /// </summary>
    public Tween AfterFinish(Action<View> action)
    {
        _afterFinishActions.Add(action);
        return this;
    }

    /// <summary>
    /// Animate from where the view is now, after the tween given to <see cref="After"/> when that one is running.
    /// A view that is not on screen yet jumps to the end instead (see <see cref="Complete"/>).
    /// </summary>
    /// <exception cref="InvalidOperationException">Not called on the app's main thread.</exception>
    public void Run()
    {
        ThrowUnlessMainThread();
        MarkAsLatest();

        // A tween asked for twice while it waits still starts once.
        StopWaiting();
        if (_previous is not null && _previous.IsRunning)
        {
            _previous.Ended += OnPreviousEnded;
            return;
        }

        Start();
    }

    /// <summary>
    /// Jump to the end without animating, with the actions before and after it: for a view that should show a state at once, such as one on a page that just opened.
    /// </summary>
    /// <exception cref="InvalidOperationException">Not called on the app's main thread.</exception>
    public void Complete()
    {
        ThrowUnlessMainThread();
        MarkAsLatest();
        StopWaiting();
        _target.AbortAnimation(_animationName);

        RunActions(_beforeStartActions);
        foreach (TweenedProperty property in _properties)
            property.Finish(_target);

        RunActions(_afterFinishActions);
    }

    private static void ThrowUnlessMainThread()
    {
        if (!MainThread.IsMainThread)
            throw new InvalidOperationException("A tween can only change a view on the app's main thread.");
    }

    private void Start()
    {
        // Animations need the view's platform side, which a view that is not on screen yet does not have.
        if (_target.Handler is null)
        {
            Complete();
            return;
        }

        _target.AbortAnimation(_animationName);
        RunActions(_beforeStartActions);

        Animation animation = new Animation();
        foreach (TweenedProperty property in _properties)
            animation.Add(0, 1, property.CreateAnimation(_target));

        IsRunning = true;
        animation.Commit(
            _target,
            _animationName,
            length: (uint)_length.TotalMilliseconds,
            easing: _easing,
            finished: OnFinished);

        void OnFinished(double value, bool isCancelled)
        {
            IsRunning = false;
            if (!isCancelled)
                RunActions(_afterFinishActions);

            Ended?.Invoke(this, EventArgs.Empty);
        }
    }

    // The tween waited for ended; it starts unless another tween for the same view was asked for meanwhile.
    private void OnPreviousEnded(object? sender, EventArgs eventArgs)
    {
        StopWaiting();
        if (IsLatest())
            Start();
    }

    private void StopWaiting()
    {
        if (_previous is not null)
            _previous.Ended -= OnPreviousEnded;
    }

    private void MarkAsLatest() =>
        LatestTweens.GetOrCreateValue(_target)[_animationName] = this;

    private bool IsLatest() =>
        LatestTweens.TryGetValue(_target, out Dictionary<string, Tween>? latestTweens)
            && latestTweens.TryGetValue(_animationName, out Tween? latestTween)
            && latestTween == this;

    private void RunActions(List<Action<View>> actions)
    {
        foreach (Action<View> action in actions)
            action(_target);
    }

    // One number of the view that the tween moves.
    private sealed class TweenedProperty
    {
        private readonly Func<View, double> _get;
        private readonly Action<View, double> _set;
        private readonly Func<View, double> _target;

        public TweenedProperty(Func<View, double> get, Action<View, double> set, Func<View, double> target)
        {
            _get = get;
            _set = set;
            _target = target;
        }

        public Animation CreateAnimation(View view) =>
            new Animation(value => _set(view, value), _get(view), _target(view));

        public void Finish(View view) =>
            _set(view, _target(view));
    }
}
