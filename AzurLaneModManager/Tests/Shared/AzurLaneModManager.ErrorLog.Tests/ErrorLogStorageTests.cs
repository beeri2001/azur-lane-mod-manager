using AzurLaneModManager.Tests.Support;

namespace AzurLaneModManager.ErrorLog.Tests;

public sealed class ErrorLogStorageTests
{
    private static readonly DateOnly Day = new DateOnly(2026, 11, 5);

    [Fact]
    public void AppendsTheEntriesOfOneDayToOneFileInOrder()
    {
        using TemporaryDirectory directory = new TemporaryDirectory();
        ErrorLogStorage storage = new ErrorLogStorage(directory.Path);

        storage.Append(Day, "first\n");
        storage.Append(Day, "second\n");

        Assert.Equal("first\nsecond\n", File.ReadAllText(Path.Combine(directory.Path, "errors-2026-11-05.log")));
    }

    [Fact]
    public void WritesEachDayToItsOwnFile()
    {
        using TemporaryDirectory directory = new TemporaryDirectory();
        ErrorLogStorage storage = new ErrorLogStorage(directory.Path);

        storage.Append(Day, "today\n");
        storage.Append(Day.AddDays(1), "tomorrow\n");

        Assert.Equal("today\n", File.ReadAllText(Path.Combine(directory.Path, "errors-2026-11-05.log")));
        Assert.Equal("tomorrow\n", File.ReadAllText(Path.Combine(directory.Path, "errors-2026-11-06.log")));
    }

    [Fact]
    public void CreatesTheDirectoryWhenItIsMissing()
    {
        using TemporaryDirectory directory = new TemporaryDirectory();
        string logDirectory = Path.Combine(directory.Path, "not", "there");
        ErrorLogStorage storage = new ErrorLogStorage(logDirectory);

        storage.Append(Day, "entry\n");

        Assert.True(File.Exists(Path.Combine(logDirectory, "errors-2026-11-05.log")));
    }

    [Fact]
    public void DeletesOnlyTheDayFilesBeforeTheFirstKeptDay()
    {
        using TemporaryDirectory directory = new TemporaryDirectory();
        ErrorLogStorage storage = new ErrorLogStorage(directory.Path);
        storage.Append(Day.AddDays(-10), "old\n");
        storage.Append(Day.AddDays(-1), "kept\n");
        storage.Append(Day, "today\n");
        File.WriteAllText(Path.Combine(directory.Path, "errors-not-a-day.log"), "other");
        File.WriteAllText(Path.Combine(directory.Path, "notes.txt"), "other");

        storage.DeleteBefore(Day.AddDays(-1));

        IEnumerable<string> query =
            from path in Directory.EnumerateFiles(directory.Path)
            orderby path
            select Path.GetFileName(path);

        List<string> remainingNames = query.ToList();
        Assert.Equal(["errors-2026-11-04.log", "errors-2026-11-05.log", "errors-not-a-day.log", "notes.txt"], remainingNames);
    }

    [Fact]
    public void DeletingInAMissingDirectoryDoesNothing()
    {
        using TemporaryDirectory directory = new TemporaryDirectory();
        string logDirectory = Path.Combine(directory.Path, "not-there");
        ErrorLogStorage storage = new ErrorLogStorage(logDirectory);

        storage.DeleteBefore(Day);

        Assert.False(Directory.Exists(logDirectory));
    }
}
