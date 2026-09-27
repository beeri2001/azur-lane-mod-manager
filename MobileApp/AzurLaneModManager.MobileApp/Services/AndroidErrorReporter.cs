using System.Diagnostics;
using AzurLaneModManager.Mvvm;

namespace AzurLaneModManager.MobileApp.Services;

/// <summary>
/// Logs a failure to Android's log, and stops the debugger when one is attached, so a failure is noticed at once.
/// </summary>
public sealed class AndroidErrorReporter : IErrorReporter
{
    public void Report(Exception exception, string what)
    {
        Android.Util.Log.Error(nameof(AndroidErrorReporter), $"{what} failed: {exception}");

        if (Debugger.IsAttached)
            Debugger.Break();
    }
}
