using System.Windows.Input;

namespace AzurLaneModManager.DesktopApp.Gestures;

/// <summary>
/// The mouse wheel turned over the view it belongs to.
/// It goes in a view's GestureRecognizers as a <see cref="TapGestureRecognizer"/> does, and runs <see cref="Command"/> with how far the wheel turned, in notches (a
///  <see cref="double"/>: a precise touchpad turns parts of one), away from the user positive.
/// The turn does not scroll what the view is in.
/// MAUI does not know it: <see cref="GestureListener"/> makes it work.
/// </summary>
public sealed class WheelGestureRecognizer : GestureRecognizer
{
    public static readonly BindableProperty CommandProperty =
        BindableProperty.Create(nameof(Command), typeof(ICommand), typeof(WheelGestureRecognizer));

    /// <summary>
    /// Run with the turn in notches, if it can run.
    /// </summary>
    public ICommand? Command
    {
        get => (ICommand?)GetValue(CommandProperty);
        set => SetValue(CommandProperty, value);
    }

    /// <summary>
    /// Tell the view the wheel turned (<see cref="GestureListener"/>).
    /// </summary>
    internal void SendTurned(double notches)
    {
        ICommand? command = Command;
        if (command is not null && command.CanExecute(notches))
            command.Execute(notches);
    }
}
