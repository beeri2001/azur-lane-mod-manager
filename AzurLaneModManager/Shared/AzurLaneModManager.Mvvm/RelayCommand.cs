using System.Windows.Input;

namespace AzurLaneModManager.Mvvm;

/// <summary>
/// A command that runs a synchronous action.
/// A failure is reported to the <see cref="IErrorReporter"/> and does not escape, because the UI that calls <see cref="ICommand.Execute"/> has nothing to catch it with.
/// </summary>
public sealed class RelayCommand : ICommand
{
    private readonly Action<object?> _execute;
    private readonly Func<object?, bool>? _canExecute;
    private readonly IErrorReporter _errorReporter;
    private readonly string _name;

    public event EventHandler? CanExecuteChanged;

    /// <param name="execute">The action the command runs, given the binding's command parameter.</param>
    /// <param name="canExecute">Whether the command can run for a command parameter; null when it always can.</param>
    /// <param name="errorReporter">Where a failure of <paramref name="execute"/> is reported.</param>
    /// <param name="name">What the command does, for the failure report (for example "Opening the mod library").</param>
    public RelayCommand(Action<object?> execute, Func<object?, bool>? canExecute, IErrorReporter errorReporter, string name)
    {
        _execute = execute;
        _canExecute = canExecute;
        _errorReporter = errorReporter;
        _name = name;
    }

    public bool CanExecute(object? parameter) =>
        _canExecute?.Invoke(parameter) ?? true;

    public void Execute(object? parameter)
    {
        if (!CanExecute(parameter))
            return;

        try
        {
            _execute(parameter);
        }
        catch (Exception exception)
        {
            _errorReporter.Report(exception, _name);
        }
    }

    /// <summary>
    /// Tell the UI to ask <see cref="CanExecute"/> again, after what it depends on changed.
    /// </summary>
    public void RaiseCanExecuteChanged() =>
        CanExecuteChanged?.Invoke(this, EventArgs.Empty);
}
