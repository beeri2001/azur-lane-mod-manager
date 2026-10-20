using System.Windows.Input;

namespace AzurLaneModManager.DesktopApp.Gestures;

/// <summary>
/// A click on the view it belongs to, which runs another command with Ctrl or Shift held down: <see cref="Command"/>
/// for a plain click, <see cref="ControlCommand"/> for Ctrl+click and <see cref="ShiftCommand"/> for Shift+click, each
/// with <see cref="CommandParameter"/>. It goes in a view's GestureRecognizers as a <see cref="TapGestureRecognizer"/>
/// does. MAUI does not know it: <see cref="GestureListener"/> makes it work.
/// </summary>
public sealed class ClickGestureRecognizer : GestureRecognizer
{
    public static readonly BindableProperty CommandProperty =
        BindableProperty.Create(nameof(Command), typeof(ICommand), typeof(ClickGestureRecognizer));

    public static readonly BindableProperty ControlCommandProperty =
        BindableProperty.Create(nameof(ControlCommand), typeof(ICommand), typeof(ClickGestureRecognizer));

    public static readonly BindableProperty ShiftCommandProperty =
        BindableProperty.Create(nameof(ShiftCommand), typeof(ICommand), typeof(ClickGestureRecognizer));

    public static readonly BindableProperty CommandParameterProperty =
        BindableProperty.Create(nameof(CommandParameter), typeof(object), typeof(ClickGestureRecognizer));

    public ICommand? Command
    {
        get => (ICommand?)GetValue(CommandProperty);
        set => SetValue(CommandProperty, value);
    }

    /// <summary>
    /// Run instead of <see cref="Command"/> when Ctrl is held down; without it, a Ctrl+click is a plain click.
    /// </summary>
    public ICommand? ControlCommand
    {
        get => (ICommand?)GetValue(ControlCommandProperty);
        set => SetValue(ControlCommandProperty, value);
    }

    /// <summary>
    /// Run instead of <see cref="Command"/> when Shift is held down (and Ctrl is not); without it, a Shift+click is a
    /// plain click.
    /// </summary>
    public ICommand? ShiftCommand
    {
        get => (ICommand?)GetValue(ShiftCommandProperty);
        set => SetValue(ShiftCommandProperty, value);
    }

    public object? CommandParameter
    {
        get => GetValue(CommandParameterProperty);
        set => SetValue(CommandParameterProperty, value);
    }

    /// <summary>
    /// Run the command for the keys held down during the click (<see cref="GestureListener"/>).
    /// </summary>
    internal void SendClicked(bool isControlDown, bool isShiftDown)
    {
        ICommand? command = Command;
        if (isControlDown && ControlCommand is not null)
            command = ControlCommand;
        else if (isShiftDown && ShiftCommand is not null)
            command = ShiftCommand;

        if (command is not null && command.CanExecute(CommandParameter))
            command.Execute(CommandParameter);
    }
}
