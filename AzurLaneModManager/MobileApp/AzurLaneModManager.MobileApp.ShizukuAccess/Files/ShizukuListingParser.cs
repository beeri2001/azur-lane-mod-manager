using AzurLaneModManager.Core.AzurLaneFiles;
using AzurLaneModManager.Core.AzurLaneFiles.Exceptions;

namespace AzurLaneModManager.MobileApp.ShizukuAccess.Files;

/// <summary>
/// Reads the output of the directory listing command. Every line is "type|size|name": the type is "d" for a
/// directory or "f" for a regular file, the size is in bytes, and the name is everything after the second '|'.
/// The "d" and "f" are labels printed by the listing command itself, one for each kind of entry it matches,
/// because the find on Android has no way to print the type directly.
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
            string[] parts = line.Split('|', 3);
            if (parts.Length != 3)
                throw new AzurLaneFileOperationFailedException("list", $"unexpected listing line: {line}");

            string entryTypeLabel = parts[0];
            string sizeText = parts[1];
            string name = parts[2];

            if (!EntryTypesByLabel.TryGetValue(entryTypeLabel, out ListedEntryType entryType) || !long.TryParse(sizeText, out long length))
                throw new AzurLaneFileOperationFailedException("list", $"unexpected listing line: {line}");

            bool isDirectory = entryType == ListedEntryType.Directory;
            entries.Add(new AzurLaneFileEntry(name, directoryPrefix + name, isDirectory, length));
        }

        return entries;
    }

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
