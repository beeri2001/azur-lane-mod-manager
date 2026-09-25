using System.ComponentModel;
using System.Runtime.CompilerServices;
using System.Windows.Input;

namespace AzurLaneModManager.Mvvm;

/// <summary>
/// The base of the view models: property change notification and the way commands are made.
/// </summary>
public abstract class ViewModelBase : INotifyPropertyChanged
{
    private readonly IErrorReporter _errorReporter;

    public event PropertyChangedEventHandler? PropertyChanged;

    protected ViewModelBase(IErrorReporter errorReporter)
    {
        _errorReporter = errorReporter;
    }

    /// <summary>
    /// A command that runs <paramref name="execute"/>. <paramref name="name"/> says what it does, for the failure report.
    /// </summary>
    protected RelayCommand CreateCommand(string name, Action execute, Func<bool>? canExecute = null)
    {
        return new RelayCommand(_ => execute(), canExecute is null ? null : _ => canExecute(), _errorReporter, name);
    }

    /// <summary>
    /// A command that gets the binding's <c>CommandParameter</c>, as a <typeparamref name="TParameter"/>.
    /// </summary>
    protected RelayCommand CreateCommand<TParameter>(string name, Action<TParameter> execute)
    {
        return new RelayCommand(parameter => execute((TParameter)parameter!), null, _errorReporter, name);
    }

    /// <summary>
    /// A command that runs asynchronous work, and cannot be started again while it runs.
    /// </summary>
    protected AsyncRelayCommand CreateAsyncCommand(string name, Func<Task> execute, Func<bool>? canExecute = null)
    {
        return new AsyncRelayCommand(_ => execute(), canExecute is null ? null : _ => canExecute(), _errorReporter, name);
    }

    /// <summary>
    /// The same, getting the binding's <c>CommandParameter</c> as a <typeparamref name="TParameter"/>.
    /// </summary>
    protected AsyncRelayCommand CreateAsyncCommand<TParameter>(string name, Func<TParameter, Task> execute)
    {
        return new AsyncRelayCommand(parameter => execute((TParameter)parameter!), null, _errorReporter, name);
    }

    /// <returns>Whether the value changed (and <see cref="PropertyChanged"/> was raised).</returns>
    protected bool SetProperty<T>(ref T field, T value, [CallerMemberName] string? propertyName = null)
    {
        if (EqualityComparer<T>.Default.Equals(field, value))
            return false;

        field = value;
        OnPropertyChanged(propertyName);
        return true;
    }

    protected void OnPropertyChanged(string? propertyName)
    {
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
    }
}
