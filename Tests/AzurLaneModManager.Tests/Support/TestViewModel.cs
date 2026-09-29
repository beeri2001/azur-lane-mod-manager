using AzurLaneModManager.Mvvm;

namespace AzurLaneModManager.Tests.Support;

/// <summary>
/// A minimal <see cref="ViewModelBase"/> for testing commands and property change notification.
/// </summary>
internal sealed class TestViewModel : ViewModelBase
{
    private string _text = string.Empty;

    public TestViewModel(IErrorReporter errorReporter)
        : base(errorReporter)
    {
    }

    public string Text
    {
        get => _text;
        set => SetProperty(ref _text, value);
    }

    public RelayCommand MakeCommand(string name, Action execute, Func<bool>? canExecute = null) =>
        CreateCommand(name, execute, canExecute);

    public RelayCommand MakeCommand<TParameter>(string name, Action<TParameter> execute) =>
        CreateCommand(name, execute);

    public AsyncRelayCommand MakeAsyncCommand(string name, Func<Task> execute, Func<bool>? canExecute = null) =>
        CreateAsyncCommand(name, execute, canExecute);

    public AsyncRelayCommand MakeAsyncCommand<TParameter>(string name, Func<TParameter, Task> execute) =>
        CreateAsyncCommand(name, execute);
}
