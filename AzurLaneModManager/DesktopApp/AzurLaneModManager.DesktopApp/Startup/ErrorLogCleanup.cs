using AzurLaneModManager.ErrorLog;

namespace AzurLaneModManager.DesktopApp.Startup;

/// <summary>
/// The error log's files of the days before the last two weeks go at the start, so the log does not keep growing.
/// </summary>
public sealed class ErrorLogCleanup : IStartupWork
{
    private const int KeptDayCount = 14;

    private readonly ErrorLogStorage _errorLogStorage;

    public string Description => "Deleting the old files of the error log";

    public ErrorLogCleanup(ErrorLogStorage errorLogStorage)
    {
        _errorLogStorage = errorLogStorage;
    }

    public Task RunAsync() =>
        Task.Run(DeleteOldFiles);

    private void DeleteOldFiles()
    {
        DateOnly today = DateOnly.FromDateTime(DateTime.Now);
        _errorLogStorage.DeleteBefore(today.AddDays(1 - KeptDayCount));
    }
}
