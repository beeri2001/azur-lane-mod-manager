using System.Windows.Input;

namespace AzurLaneModManager.DesktopApp.Gestures;

/// <summary>
/// Dragging over the view it belongs to with the mouse's left button, a finger or a pen held down.
/// It goes in a view's GestureRecognizers as a <see cref="TapGestureRecognizer"/> does, and runs <see cref="Command"/> with a <see cref="PointerDrag"/> each time
///  the pointer moves while pressed.
/// Not MAUI's pan, which follows touch only on Windows, and not its drag and drop: <see cref="GestureListener"/> makes it work.
/// </summary>
public sealed class PointerDragGestureRecognizer : GestureRecognizer
{
    public static readonly BindableProperty CommandProperty =
        BindableProperty.Create(nameof(Command), typeof(ICommand), typeof(PointerDragGestureRecognizer));

    /// <summary>
    /// Run with a <see cref="PointerDrag"/> each time the pressed pointer moves, if it can run.
    /// </summary>
    public ICommand? Command
    {
        get => (ICommand?)GetValue(CommandProperty);
        set => SetValue(CommandProperty, value);
    }

    /// <summary>
    /// Tell the view the pressed pointer moved (<see cref="GestureListener"/>).
    /// </summary>
    internal void SendDragged(PointerDrag drag)
    {
        ICommand? command = Command;
        if (command is not null && command.CanExecute(drag))
            command.Execute(drag);
    }
}
