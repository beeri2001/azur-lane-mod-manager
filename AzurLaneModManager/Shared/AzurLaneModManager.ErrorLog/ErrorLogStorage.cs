using System.Globalization;

namespace AzurLaneModManager.ErrorLog;

/// <summary>
/// The directory of the error log: one file a day ("errors-2026-11-05.log"), each entry appended to the file of its day.
/// Other files in the directory are never touched.
/// </summary>
public sealed class ErrorLogStorage
{
    private const string FileNamePrefix = "errors-";
    private const string FileExtension = ".log";
    private const string DateFormat = "yyyy-MM-dd";

    private readonly Lock _fileLock = new Lock();

    public string DirectoryPath { get; }

    public ErrorLogStorage(string directoryPath)
    {
        DirectoryPath = directoryPath;
    }

    /// <summary>
    /// Append <paramref name="entry"/> to the file of <paramref name="date"/>, creating the directory and the file when
    /// they are missing.
    /// </summary>
    /// <exception cref="IOException">The directory or the file could not be written.</exception>
    /// <exception cref="UnauthorizedAccessException">The directory or the file may not be written.</exception>
    public void Append(DateOnly date, string entry)
    {
        string path = Path.Combine(DirectoryPath, FileNamePrefix + date.ToString(DateFormat, CultureInfo.InvariantCulture) + FileExtension);

        lock (_fileLock)
        {
            Directory.CreateDirectory(DirectoryPath);
            File.AppendAllText(path, entry);
        }
    }

    /// <summary>
    /// Delete the files of the days before <paramref name="firstKeptDate"/>.
    /// </summary>
    /// <exception cref="IOException">A file could not be deleted.</exception>
    /// <exception cref="UnauthorizedAccessException">A file may not be deleted.</exception>
    public void DeleteBefore(DateOnly firstKeptDate)
    {
        lock (_fileLock)
        {
            if (!Directory.Exists(DirectoryPath))
                return;

            IEnumerable<string> query =
                from path in Directory.EnumerateFiles(DirectoryPath, FileNamePrefix + "*" + FileExtension)
                let date = ReadDate(path)
                where date is not null
                where date < firstKeptDate
                select path;

            List<string> oldPaths = query.ToList();
            foreach (string path in oldPaths)
                File.Delete(path);
        }
    }

    // The day in a log file's name; null for a file of the same pattern that is not a day's file.
    private static DateOnly? ReadDate(string path)
    {
        string name = Path.GetFileNameWithoutExtension(path);
        string dateText = name[FileNamePrefix.Length..];

        return DateOnly.TryParseExact(dateText, DateFormat, CultureInfo.InvariantCulture, DateTimeStyles.None, out DateOnly date) ? date : null;
    }
}
