using System.Windows.Input;

namespace AzurLaneModManager.Mvvm;

/// <summary>
/// A command that runs asynchronous work. While it runs it cannot be started again (a second tap does nothing), and a
/// failure is reported to the <see cref="IErrorReporter"/> and does not escape.
/// </summary>
public sealed class AsyncRelayCommand : ICommand
{
    private readonly Func<object?, Task> _execute;
    private readonly Func<object?, bool>? _canExecute;
    private readonly IErrorReporter _errorReporter;
    private readonly string _name;
    private bool _isRunning;
    private Task _lastExecution = Task.CompletedTask;

    public event EventHandler? CanExecuteChanged;

    /// <param name="execute">The work the command runs, given the binding's command parameter.</param>
    /// <param name="canExecute">Whether the command can run for a command parameter; null when it always can.</param>
    /// <param name="errorReporter">Where a failure of <paramref name="execute"/> is reported.</param>
    /// <param name="name">What the command does, for the failure report (for example "Syncing the library").</param>
    public AsyncRelayCommand(Func<object?, Task> execute, Func<object?, bool>? canExecute, IErrorReporter errorReporter, string name)
    {
        _execute = execute;
        _canExecute = canExecute;
        _errorReporter = errorReporter;
        _name = name;
    }

    /// <summary>
    /// Whether the command is running right now.
    /// </summary>
    public bool IsRunning => _isRunning;

    public bool CanExecute(object? parameter) =>
        !_isRunning && (_canExecute?.Invoke(parameter) ?? true);

    /// <summary>
    /// The UI's entry point. It starts <see cref="ExecuteAsync"/> and does not wait for it, which is safe because
    /// <see cref="ExecuteAsync"/> never throws.
    /// </summary>
    public void Execute(object? parameter) =>
        _lastExecution = ExecuteAsync(parameter);

    /// <summary>
    /// The run that <see cref="Execute"/> started last (finished when there was none), for whoever needs to wait for it.
    /// </summary>
    public Task LastExecution => _lastExecution;

    /// <summary>
    /// Run the command and wait for it to finish. Does nothing when it cannot run. Never throws: a failure is reported.
    /// </summary>
    public async Task ExecuteAsync(object? parameter)
    {
        if (!CanExecute(parameter))
            return;

        SetRunning(true);
        try
        {
            await _execute(parameter);
        }
        catch (Exception exception)
        {
            _errorReporter.Report(exception, _name);
        }
        finally
        {
            SetRunning(false);
        }
    }

    /// <summary>
    /// Tell the UI to ask <see cref="CanExecute"/> again, after what it depends on changed.
    /// </summary>
    public void RaiseCanExecuteChanged() =>
        CanExecuteChanged?.Invoke(this, EventArgs.Empty);

    private void SetRunning(bool isRunning)
    {
        _isRunning = isRunning;
        RaiseCanExecuteChanged();
    }
}
