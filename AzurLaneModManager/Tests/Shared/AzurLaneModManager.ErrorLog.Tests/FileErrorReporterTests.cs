using AzurLaneModManager.ErrorLog.Tests.Support;
using AzurLaneModManager.Tests.Support;

namespace AzurLaneModManager.ErrorLog.Tests;

public sealed class FileErrorReporterTests
{
    private static readonly DateTimeOffset UtcNow = new DateTimeOffset(2026, 11, 5, 20, 15, 30, 123, TimeSpan.Zero);

    [Fact]
    public void WritesTheTimeWhatFailedAndTheExceptionToTheDaysFile()
    {
        using TemporaryDirectory directory = new TemporaryDirectory();
        FileErrorReporter reporter = new FileErrorReporter(new ErrorLogStorage(directory.Path), new FixedTimeProvider(UtcNow, TimeSpan.Zero));
        InvalidOperationException exception = new InvalidOperationException("boom");

        reporter.Report(exception, "Saving the mod");

        string text = File.ReadAllText(Path.Combine(directory.Path, "errors-2026-11-05.log"));
        Assert.StartsWith("2026-11-05 20:15:30.123 +00:00 Saving the mod failed:", text);
        Assert.Contains(exception.ToString(), text);
    }

    [Fact]
    public void NamesTheFileAfterTheLocalDay()
    {
        using TemporaryDirectory directory = new TemporaryDirectory();
        FileErrorReporter reporter = new FileErrorReporter(new ErrorLogStorage(directory.Path), new FixedTimeProvider(UtcNow, TimeSpan.FromHours(10)));

        reporter.Report(new InvalidOperationException("boom"), "Saving the mod");

        string text = File.ReadAllText(Path.Combine(directory.Path, "errors-2026-11-06.log"));
        Assert.StartsWith("2026-11-06 06:15:30.123 +10:00 Saving the mod failed:", text);
    }

    [Fact]
    public void DoesNotThrowWhenTheLogCannotBeWritten()
    {
        using TemporaryDirectory directory = new TemporaryDirectory();
        // A file where the log's directory should be: the directory cannot be created.
        string blockedPath = Path.Combine(directory.Path, "blocked");
        File.WriteAllText(blockedPath, "a file");
        FileErrorReporter reporter = new FileErrorReporter(new ErrorLogStorage(blockedPath), new FixedTimeProvider(UtcNow, TimeSpan.Zero));

        reporter.Report(new InvalidOperationException("boom"), "Saving the mod");

        Assert.True(File.Exists(blockedPath));
    }
}
