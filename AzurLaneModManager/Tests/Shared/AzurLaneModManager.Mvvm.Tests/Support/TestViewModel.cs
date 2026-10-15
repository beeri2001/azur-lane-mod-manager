namespace AzurLaneModManager.Mvvm.Tests.Support;

/// <summary>
/// A minimal <see cref="ViewModelBase"/> for testing commands and property change notification.
/// </summary>
internal sealed class TestViewModel : ViewModelBase
{
    private string _text = string.Empty;

    /// <param name="errorReporter">Where the commands report a failure.</param>
    /// <param name="commandFailureHandler">What gets a failure of an asynchronous command first; one that handles nothing when null.</param>
    public TestViewModel(IErrorReporter errorReporter, ICommandFailureHandler? commandFailureHandler = null)
        : base(errorReporter, commandFailureHandler ?? new RecordingCommandFailureHandler())
    {
    }

    public string Text
    {
        get => _text;
        set => SetProperty(ref _text, value);
    }

    // The base class's command factories, made public so a test can create commands the way a view model does.

    public new RelayCommand CreateCommand(string name, Action execute, Func<bool>? canExecute = null) =>
        base.CreateCommand(name, execute, canExecute);

    public new RelayCommand CreateCommand<TParameter>(string name, Action<TParameter> execute) =>
        base.CreateCommand(name, execute);

    public new AsyncRelayCommand CreateAsyncCommand(string name, Func<Task> execute, Func<bool>? canExecute = null) =>
        base.CreateAsyncCommand(name, execute, canExecute);

    public new AsyncRelayCommand CreateAsyncCommand<TParameter>(string name, Func<TParameter, Task> execute) =>
        base.CreateAsyncCommand(name, execute);
}
