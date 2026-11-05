using System.ComponentModel;
using System.Linq.Expressions;

namespace AzurLaneModManager.Ui.Animations;

/// <summary>
/// Runs tweens when a view model's properties change, so a view only says which tween belongs to which property and value.
/// When a tween is registered, and when the owner view comes back on screen, the view jumps to the state that matches the
/// view model's current values without animating; only the changes after that are animated. Listens to the view model only
/// while the owner view is on screen; <see cref="Dispose"/> stops it for good.
/// </summary>
/// <typeparam name="TViewModel">The view model whose properties start the tweens.</typeparam>
public sealed class PropertyTweener<TViewModel> : IDisposable where TViewModel : class, INotifyPropertyChanged
{
    private readonly TViewModel _viewModel;
    private readonly VisualElement _owner;
    private readonly List<Registration> _registrations = new List<Registration>();
    private bool _isListening;

    /// <param name="viewModel">The view model to listen to.</param>
    /// <param name="owner">
    /// The view the tweens belong to: the tweener listens while it is on screen, so a view the app no longer shows is not
    /// kept alive by a view model that lives longer.
    /// </param>
    public PropertyTweener(TViewModel viewModel, VisualElement owner)
    {
        _viewModel = viewModel;
        _owner = owner;

        _owner.Loaded += OnOwnerLoaded;
        _owner.Unloaded += OnOwnerUnloaded;
        StartListening();
    }

    /// <summary>
    /// Run <paramref name="tween"/> whenever <paramref name="property"/> changes to <paramref name="value"/>.
    /// </summary>
    /// <param name="property">The property, as a lambda that reads it: viewModel => viewModel.IsShown.</param>
    /// <param name="value">The value that starts the tween.</param>
    /// <param name="tween">The tween to run.</param>
    /// <exception cref="ArgumentException"><paramref name="property"/> does not read a property of the view model.</exception>
    public PropertyTweener<TViewModel> When<TValue>(Expression<Func<TViewModel, TValue>> property, TValue value, Tween tween) =>
        Register(new ValueRegistration<TValue>(property, value, tween));

    /// <summary>
    /// Run the tween that <paramref name="createTween"/> creates for the new value whenever <paramref name="property"/>
    /// changes, for example to glide a bar to it.
    /// </summary>
    /// <param name="property">The property, as a lambda that reads it: viewModel => viewModel.Fraction.</param>
    /// <param name="createTween">Creates the tween for a new value.</param>
    /// <exception cref="ArgumentException"><paramref name="property"/> does not read a property of the view model.</exception>
    public PropertyTweener<TViewModel> OnChange<TValue>(Expression<Func<TViewModel, TValue>> property, Func<TValue, Tween> createTween) =>
        Register(new ChangeRegistration<TValue>(property, createTween));

    public void Dispose()
    {
        StopListening();
        _owner.Loaded -= OnOwnerLoaded;
        _owner.Unloaded -= OnOwnerUnloaded;
    }

    private PropertyTweener<TViewModel> Register(Registration registration)
    {
        _registrations.Add(registration);
        registration.Complete(_viewModel);

        return this;
    }

    // The values may have changed while the view was off screen: it shows the current state at once.
    private void OnOwnerLoaded(object? sender, EventArgs eventArgs)
    {
        if (_isListening)
            return;

        StartListening();
        foreach (Registration registration in _registrations)
            registration.Complete(_viewModel);
    }

    private void OnOwnerUnloaded(object? sender, EventArgs eventArgs) =>
        StopListening();

    private void StartListening()
    {
        if (_isListening)
            return;

        _viewModel.PropertyChanged += OnPropertyChanged;
        _isListening = true;
    }

    private void StopListening()
    {
        if (!_isListening)
            return;

        _viewModel.PropertyChanged -= OnPropertyChanged;
        _isListening = false;
    }

    // A view model may report a change from any thread; the tweens run where the view lives.
    private void OnPropertyChanged(object? sender, PropertyChangedEventArgs eventArgs)
    {
        if (MainThread.IsMainThread)
        {
            RunTweens(eventArgs.PropertyName);
            return;
        }

        _owner.Dispatcher.Dispatch(() => RunTweens(eventArgs.PropertyName));
    }

    private void RunTweens(string? propertyName)
    {
        foreach (Registration registration in _registrations)
        {
            if (registration.PropertyName == propertyName)
                registration.Run(_viewModel);
        }
    }

    private static string GetPropertyName(LambdaExpression property)
    {
        // A value type read through an object-typed lambda comes wrapped in a conversion.
        Expression body = property.Body is UnaryExpression conversion ? conversion.Operand : property.Body;
        if (body is MemberExpression member && member.Expression is ParameterExpression)
            return member.Member.Name;

        throw new ArgumentException($"'{property}' does not read a property of the view model.", nameof(property));
    }

    // A property and what to do when it changes.
    private abstract class Registration
    {
        protected Registration(string propertyName)
        {
            PropertyName = propertyName;
        }

        public string PropertyName { get; }

        // Animate to the state for the current value, if it changed.
        public abstract void Run(TViewModel viewModel);

        // Jump to the state for the current value.
        public abstract void Complete(TViewModel viewModel);
    }

    // Reads the property and keeps the value it last acted on: a view model may report a property again without a change,
    // and such a report is ignored.
    private abstract class PropertyRegistration<TValue> : Registration
    {
        private readonly Func<TViewModel, TValue> _read;
        private TValue? _previousValue;

        protected PropertyRegistration(Expression<Func<TViewModel, TValue>> property) : base(GetPropertyName(property))
        {
            _read = property.Compile();
        }

        public override void Run(TViewModel viewModel)
        {
            TValue value = _read(viewModel);
            if (EqualityComparer<TValue>.Default.Equals(value, _previousValue))
                return;

            _previousValue = value;
            OnChanged(value);
        }

        public override void Complete(TViewModel viewModel)
        {
            TValue value = _read(viewModel);
            _previousValue = value;
            OnCompleted(value);
        }

        protected abstract void OnChanged(TValue value);

        protected abstract void OnCompleted(TValue value);
    }

    // A tween for one value of the property.
    private sealed class ValueRegistration<TValue> : PropertyRegistration<TValue>
    {
        private readonly TValue _value;
        private readonly Tween _tween;

        public ValueRegistration(Expression<Func<TViewModel, TValue>> property, TValue value, Tween tween) : base(property)
        {
            _value = value;
            _tween = tween;
        }

        protected override void OnChanged(TValue value)
        {
            if (IsTriggerValue(value))
                _tween.Run();
        }

        protected override void OnCompleted(TValue value)
        {
            if (IsTriggerValue(value))
                _tween.Complete();
        }

        private bool IsTriggerValue(TValue value) =>
            EqualityComparer<TValue>.Default.Equals(value, _value);
    }

    // A tween created for every new value of the property.
    private sealed class ChangeRegistration<TValue> : PropertyRegistration<TValue>
    {
        private readonly Func<TValue, Tween> _createTween;

        public ChangeRegistration(Expression<Func<TViewModel, TValue>> property, Func<TValue, Tween> createTween) : base(property)
        {
            _createTween = createTween;
        }

        protected override void OnChanged(TValue value) =>
            _createTween(value).Run();

        protected override void OnCompleted(TValue value) =>
            _createTween(value).Complete();
    }
}
