using System.Diagnostics;
using AzurLaneModManager.Mvvm;

namespace AzurLaneModManager.DesktopApp.Services;

/// <summary>
/// Writes a failure to the debug output, and stops the debugger when one is attached, so a failure is noticed at once.
/// </summary>
public sealed class DebugErrorReporter : IErrorReporter
{
    public void Report(Exception exception, string what)
    {
        Debug.WriteLine($"{what} failed: {exception}");

        if (Debugger.IsAttached)
            Debugger.Break();
    }
}
