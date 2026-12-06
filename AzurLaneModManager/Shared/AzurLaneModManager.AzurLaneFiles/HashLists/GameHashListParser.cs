using System.Globalization;

namespace AzurLaneModManager.AzurLaneFiles.HashLists;

/// <summary>
/// Reads one of the game's hash lists: a line "path,size,md5" per file, the path relative to the game's AssetBundles directory, with no header.
/// A line that does not have that shape is left out.
/// </summary>
public sealed class GameHashListParser
{
    private const int Md5HexLength = 32;

    /// <summary>
    /// The entries of the list <paramref name="reader"/> reads, in their order, with their paths made relative to the game's files root.
    /// </summary>
    public async Task<IReadOnlyList<GameHashListEntry>> ParseAsync(TextReader reader, CancellationToken cancellationToken)
    {
        List<GameHashListEntry> entries = [];

        while (await reader.ReadLineAsync(cancellationToken) is string line)
        {
            GameHashListEntry? entry = ParseLine(line);
            if (entry is not null)
                entries.Add(entry);
        }

        return entries;
    }

    // The path is everything before the last two commas, so a comma in a path does no harm.
    private static GameHashListEntry? ParseLine(string line)
    {
        int md5Separator = line.LastIndexOf(',');
        if (md5Separator <= 0)
            return null;

        int sizeSeparator = line.LastIndexOf(',', md5Separator - 1);
        if (sizeSeparator <= 0)
            return null;

        string path = line[..sizeSeparator];
        string sizeText = line[(sizeSeparator + 1)..md5Separator];
        string md5 = line[(md5Separator + 1)..].Trim();

        if (!long.TryParse(sizeText, NumberStyles.None, CultureInfo.InvariantCulture, out long length) || md5.Length != Md5HexLength)
            return null;

        return new GameHashListEntry($"{AzurLaneFileConstants.AssetBundlesDirectory}/{path}", length, md5.ToLowerInvariant());
    }
}
