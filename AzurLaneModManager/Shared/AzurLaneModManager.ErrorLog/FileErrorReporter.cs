using System.Diagnostics;
using System.Globalization;
using AzurLaneModManager.Mvvm;

namespace AzurLaneModManager.ErrorLog;

/// <summary>
/// Writes a failure to the error log (<see cref="ErrorLogStorage"/>) and to the debug output, and stops the debugger
/// when one is attached, so a failure is noticed at once. A log that cannot be written is only noted in the debug
/// output: reporting never throws.
/// </summary>
public sealed class FileErrorReporter : IErrorReporter
{
    private const string TimeFormat = "yyyy-MM-dd HH:mm:ss.fff zzz";

    private readonly ErrorLogStorage _storage;
    private readonly TimeProvider _timeProvider;

    public FileErrorReporter(ErrorLogStorage storage, TimeProvider timeProvider)
    {
        _storage = storage;
        _timeProvider = timeProvider;
    }

    public void Report(Exception exception, string what)
    {
        DateTimeOffset time = _timeProvider.GetLocalNow();
        string timeText = time.ToString(TimeFormat, CultureInfo.InvariantCulture);
        string entry = $"{timeText} {what} failed:{Environment.NewLine}{exception}{Environment.NewLine}{Environment.NewLine}";
        Debug.WriteLine(entry);

        try
        {
            _storage.Append(DateOnly.FromDateTime(time.DateTime), entry);
        }
        catch (Exception writeException) when (writeException is IOException or UnauthorizedAccessException)
        {
            Debug.WriteLine($"Writing the error log failed: {writeException}");
        }

        if (Debugger.IsAttached)
            Debugger.Break();
    }
}
