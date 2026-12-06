using System.Globalization;
using AzurLaneModManager.AzurLaneFiles.Exceptions;
using AzurLaneModManager.AzurLaneFiles.Files;

namespace AzurLaneModManager.MobileApp.ShizukuAccess.Files;

/// <summary>
/// Reads the output of the listing commands.
/// A directory listing has a line "type|size|time|name" per entry: the type is "d" for a directory or "f" for a regular file, the size is in bytes, the time is when
///  the entry was last written in seconds since 1970 (with a fraction), and the name is everything after the third '|'.
/// The "d" and "f" are labels printed by the listing command itself, one for each kind of entry it matches, because the find on Android has no way to print the type directly.
/// A tree listing has a line "size|time|path" per file, the path relative to the listed directory.
/// </summary>
internal static class ShizukuListingParser
{
    private static readonly IReadOnlyDictionary<string, ListedEntryType> EntryTypesByLabel = new Dictionary<string, ListedEntryType>
    {
        { "d", ListedEntryType.Directory },
        { "f", ListedEntryType.File }
    };

    public static IReadOnlyList<AzurLaneFileEntry> Parse(string directoryPath, string output)
    {
        string directoryPrefix = directoryPath.TrimEnd('/') + "/";
        List<AzurLaneFileEntry> entries = [];

        foreach (string line in output.Split('\n', StringSplitOptions.RemoveEmptyEntries))
        {
            string[] parts = line.Split('|', 4);
            if (parts.Length != 4)
                throw UnexpectedLine(line);

            string entryTypeLabel = parts[0];
            string sizeText = parts[1];
            string timeText = parts[2];
            string name = parts[3];

            if (!EntryTypesByLabel.TryGetValue(entryTypeLabel, out ListedEntryType entryType) || !long.TryParse(sizeText, out long length)
                || !TryParseTime(timeText, out DateTimeOffset lastWriteTime))
                throw UnexpectedLine(line);

            bool isDirectory = entryType == ListedEntryType.Directory;
            entries.Add(new AzurLaneFileEntry(name, directoryPrefix + name, isDirectory, length, lastWriteTime));
        }

        return entries;
    }

    public static IReadOnlyList<AzurLaneFileEntry> ParseTree(string directoryPath, string output)
    {
        string directoryPrefix = directoryPath.TrimEnd('/') + "/";
        List<AzurLaneFileEntry> entries = [];

        foreach (string line in output.Split('\n', StringSplitOptions.RemoveEmptyEntries))
        {
            string[] parts = line.Split('|', 3);
            if (parts.Length != 3)
                throw UnexpectedLine(line);

            string sizeText = parts[0];
            string timeText = parts[1];
            string relativePath = parts[2];

            if (!long.TryParse(sizeText, out long length) || !TryParseTime(timeText, out DateTimeOffset lastWriteTime) || relativePath.Length == 0)
                throw UnexpectedLine(line);

            string name = relativePath[(relativePath.LastIndexOf('/') + 1)..];
            entries.Add(new AzurLaneFileEntry(name, directoryPrefix + relativePath, false, length, lastWriteTime));
        }

        return entries;
    }

    // The time is whole seconds with an optional fraction ("1795978293.809999978"), read exactly rather than as a floating-point number, so the same text always gives
    //  the same time.
    private static bool TryParseTime(string text, out DateTimeOffset time)
    {
        time = default;

        int pointIndex = text.IndexOf('.');
        string secondsText = pointIndex < 0 ? text : text[..pointIndex];
        string fractionText = pointIndex < 0 ? string.Empty : text[(pointIndex + 1)..];

        if (!long.TryParse(secondsText, NumberStyles.None, CultureInfo.InvariantCulture, out long seconds))
            return false;

        // Ticks are tenths of a microsecond: seven digits of the fraction.
        string tickDigits = fractionText.Length > 7 ? fractionText[..7] : fractionText.PadRight(7, '0');
        if (!long.TryParse(tickDigits, NumberStyles.None, CultureInfo.InvariantCulture, out long fractionTicks))
            return false;

        time = DateTimeOffset.UnixEpoch.AddTicks(seconds * TimeSpan.TicksPerSecond + fractionTicks);
        return true;
    }

    private static AzurLaneFileOperationFailedException UnexpectedLine(string line) =>
        new AzurLaneFileOperationFailedException("list", $"unexpected listing line: {line}");

    private enum ListedEntryType
    {
        #region Containers

        Directory = 10,

        #endregion

        #region Contents

        File = 20

        #endregion
    }
}
