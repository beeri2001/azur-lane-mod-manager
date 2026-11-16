namespace AzurLaneModManager.Mvvm;

/// <summary>
/// A value that is typed in where it is shown, instead of in a pop-up: closed, its row shows the value; open, the row holds a field with the value, a button that
///  takes it, and Cancel.
/// The owner reads the current value when the entry opens, and takes (checks and saves, or connects to) what was typed; a value it does not take keeps the entry
///  open with what was typed and a warning.
/// </summary>
public sealed class InlineValueEntry : ViewModelBase
{
    private readonly Func<string> _readValue;
    private readonly Func<string, Task<string?>> _takeAsync;
    private bool _isOpen;
    private string _text = string.Empty;
    private string _warning = string.Empty;
    private bool _isTaking;

    /// <summary>
    /// Whether the row shows the field.
    /// </summary>
    public bool IsOpen
    {
        get => _isOpen;
        private set => SetProperty(ref _isOpen, value);
    }

    /// <summary>
    /// What is in the field.
    /// </summary>
    public string Text
    {
        get => _text;
        set => SetProperty(ref _text, value);
    }

    /// <summary>
    /// Why the last value typed was not taken; empty when it was, and while a value is taken.
    /// </summary>
    public string Warning
    {
        get => _warning;
        private set
        {
            if (SetProperty(ref _warning, value))
                OnPropertyChanged(nameof(HasWarning));
        }
    }

    public bool HasWarning => _warning.Length > 0;

    /// <summary>
    /// Whether the owner is taking the value, for example connecting to a typed address.
    /// </summary>
    public bool IsTaking
    {
        get => _isTaking;
        private set
        {
            if (SetProperty(ref _isTaking, value))
                CancelCommand.RaiseCanExecuteChanged();
        }
    }

    /// <summary>
    /// Show the field with the current value; an open entry keeps what was typed.
    /// </summary>
    public RelayCommand OpenCommand { get; }

    /// <summary>
    /// Give what was typed to the owner, and close the entry once it is taken.
    /// </summary>
    public AsyncRelayCommand TakeCommand { get; }

    /// <summary>
    /// Close the entry without taking anything; not while a value is taken.
    /// </summary>
    public RelayCommand CancelCommand { get; }

    /// <param name="actionName">What the entry does, for a failure's report: "Enter mod server address".</param>
    /// <param name="readValue">The current value, as the field shows it when the entry opens.</param>
    /// <param name="takeAsync">Takes what was typed; it returns why it did not, as the warning to show, or null when it took it.</param>
    /// <param name="errorReporter">Where the commands report a failure.</param>
    /// <param name="commandFailureHandler">What gets a failure of taking the value before it is reported.</param>
    public InlineValueEntry(
        string actionName,
        Func<string> readValue,
        Func<string, Task<string?>> takeAsync,
        IErrorReporter errorReporter,
        ICommandFailureHandler commandFailureHandler)
        : base(errorReporter, commandFailureHandler)
    {
        _readValue = readValue;
        _takeAsync = takeAsync;

        OpenCommand = CreateCommand(actionName, Open);
        TakeCommand = CreateAsyncCommand(actionName, TakeAsync);
        CancelCommand = CreateCommand(actionName, Cancel, () => !_isTaking);
    }

    private void Open()
    {
        if (_isOpen)
            return;

        Text = _readValue();
        Warning = string.Empty;
        IsOpen = true;
    }

    private async Task TakeAsync()
    {
        if (!_isOpen)
            return;

        Warning = string.Empty;
        IsTaking = true;
        string? warning;
        try
        {
            warning = await _takeAsync(_text);
        }
        finally
        {
            IsTaking = false;
        }

        if (warning is null)
            IsOpen = false;
        else
            Warning = warning;
    }

    private void Cancel()
    {
        if (_isTaking)
            return;

        Warning = string.Empty;
        IsOpen = false;
    }
}
