using System.Windows.Input;

namespace AzurLaneModManager.DesktopApp.Gestures;

/// <summary>
/// A press held still for a moment on the view it belongs to, with the mouse, a finger or a pen.
/// It goes in a view's GestureRecognizers as a <see cref="TapGestureRecognizer"/> does, and raises <see cref="Pressed"/> and runs <see cref="Command"/> once the
///  pointer has been held down long enough without moving; letting go after that is not a click.
/// MAUI does not know it: <see cref="GestureListener"/> makes it work.
/// </summary>
public sealed class LongPressGestureRecognizer : GestureRecognizer
{
    public static readonly BindableProperty CommandProperty =
        BindableProperty.Create(nameof(Command), typeof(ICommand), typeof(LongPressGestureRecognizer));

    public static readonly BindableProperty CommandParameterProperty =
        BindableProperty.Create(nameof(CommandParameter), typeof(object), typeof(LongPressGestureRecognizer));

    /// <summary>
    /// Run with <see cref="CommandParameter"/> when the press has been held long enough, if it can run.
    /// </summary>
    public ICommand? Command
    {
        get => (ICommand?)GetValue(CommandProperty);
        set => SetValue(CommandProperty, value);
    }

    public object? CommandParameter
    {
        get => GetValue(CommandParameterProperty);
        set => SetValue(CommandParameterProperty, value);
    }

    /// <summary>
    /// The press has been held long enough.
    /// The sender is this recognizer, whose binding context is its view's.
    /// </summary>
    public event EventHandler? Pressed;

    /// <summary>
    /// Tell the view the press has been held long enough (<see cref="GestureListener"/>).
    /// </summary>
    internal void SendPressed()
    {
        Pressed?.Invoke(this, EventArgs.Empty);

        ICommand? command = Command;
        if (command is not null && command.CanExecute(CommandParameter))
            command.Execute(CommandParameter);
    }
}
