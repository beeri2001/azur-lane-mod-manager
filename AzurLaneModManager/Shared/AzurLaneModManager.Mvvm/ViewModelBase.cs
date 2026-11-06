namespace AzurLaneModManager.Mvvm;

/// <summary>
/// The base of the view models: property change notification (from <see cref="ObservableObject"/>) and the way commands are created.
/// </summary>
public abstract class ViewModelBase : ObservableObject
{
    private readonly IErrorReporter _errorReporter;
    private readonly ICommandFailureHandler _commandFailureHandler;

    /// <param name="errorReporter">Where the commands report a failure.</param>
    /// <param name="commandFailureHandler">What gets a failure of an asynchronous command before it is reported.</param>
    protected ViewModelBase(IErrorReporter errorReporter, ICommandFailureHandler commandFailureHandler)
    {
        _errorReporter = errorReporter;
        _commandFailureHandler = commandFailureHandler;
    }

    /// <summary>
    /// A command that runs <paramref name="execute"/>.
    /// <paramref name="name"/> says what it does, for the failure report.
    /// </summary>
    protected RelayCommand CreateCommand(string name, Action execute, Func<bool>? canExecute = null) =>
        new RelayCommand(_ => execute(), canExecute is null ? null : _ => canExecute(), _errorReporter, name);

    /// <summary>
    /// A command that gets the binding's command parameter, as a <typeparamref name="TParameter"/>.
    /// </summary>
    protected RelayCommand CreateCommand<TParameter>(string name, Action<TParameter> execute) =>
        new RelayCommand(parameter => execute((TParameter)parameter!), null, _errorReporter, name);

    /// <summary>
    /// A command that runs asynchronous work, and cannot be started again while it runs.
    /// </summary>
    protected AsyncRelayCommand CreateAsyncCommand(string name, Func<Task> execute, Func<bool>? canExecute = null) =>
        new AsyncRelayCommand(_ => execute(), canExecute is null ? null : _ => canExecute(), _errorReporter, _commandFailureHandler, name);

    /// <summary>
    /// The same, getting the binding's command parameter as a <typeparamref name="TParameter"/>.
    /// </summary>
    protected AsyncRelayCommand CreateAsyncCommand<TParameter>(string name, Func<TParameter, Task> execute) =>
        new AsyncRelayCommand(parameter => execute((TParameter)parameter!), null, _errorReporter, _commandFailureHandler, name);
}
