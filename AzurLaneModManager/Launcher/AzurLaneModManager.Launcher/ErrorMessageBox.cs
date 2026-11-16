using System.Runtime.InteropServices;

namespace AzurLaneModManager.Launcher;

/// <summary>
/// Shows Windows' own message box with an error icon: the launcher has no window of its own.
/// </summary>
public sealed partial class ErrorMessageBox
{
    private const uint ErrorIcon = 0x10;

    /// <summary>
    /// Shows <paramref name="message"/> under <paramref name="title"/>, and returns once it is closed.
    /// </summary>
    /// <param name="title">The message box's title.</param>
    /// <param name="message">The text in it.</param>
    public void Show(string title, string message) =>
        MessageBox(IntPtr.Zero, message, title, ErrorIcon);

    [LibraryImport("user32.dll", EntryPoint = "MessageBoxW", StringMarshalling = StringMarshalling.Utf16)]
    private static partial int MessageBox(IntPtr ownerWindow, string text, string caption, uint type);
}
