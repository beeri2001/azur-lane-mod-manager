using AzurLaneModManager.AzurLaneFiles.Exceptions;
using AzurLaneModManager.AzurLaneFiles.Files;

namespace AzurLaneModManager.AzurLaneFiles.HashLists;

/// <summary>
/// Reads the game's hash lists: every "hashes*.csv" directly in the game's files directory (<see cref="AzurLaneGamePaths.GameFilesPath"/>), one per download group.
/// </summary>
public sealed class GameHashListReader
{
    private const string HashListPrefix = "hashes";
    private const string HashListExtension = ".csv";

    private readonly IAzurLaneFileReader _fileReader;
    private readonly GameHashListParser _parser;

    public GameHashListReader(IAzurLaneFileReader fileReader, GameHashListParser parser)
    {
        _fileReader = fileReader;
        _parser = parser;
    }

    /// <summary>
    /// All of the game's hash lists together; null when the game has none, as before it was started for the first time.
    /// </summary>
    /// <exception cref="AzurLaneFileNotFoundException">The game's files directory does not exist.</exception>
    /// <exception cref="AzurLaneFileAccessException">The lists could not be read.</exception>
    public async Task<GameHashList?> ReadAsync(CancellationToken cancellationToken)
    {
        IReadOnlyList<AzurLaneFileEntry> entries = await _fileReader.ListAsync(AzurLaneGamePaths.GameFilesPath, cancellationToken);

        IEnumerable<AzurLaneFileEntry> listQuery =
            from entry in entries
            where !entry.IsDirectory
            where entry.Name.StartsWith(HashListPrefix, StringComparison.Ordinal)
            where entry.Name.EndsWith(HashListExtension, StringComparison.Ordinal)
            select entry;

        List<AzurLaneFileEntry> lists = listQuery.ToList();
        if (lists.Count == 0)
            return null;

        List<GameHashListEntry> listEntries = [];
        foreach (AzurLaneFileEntry list in lists)
        {
            await using Stream stream = await _fileReader.OpenReadAsync(list.FullPath, cancellationToken);
            using StreamReader reader = new StreamReader(stream);

            listEntries.AddRange(await _parser.ParseAsync(reader, cancellationToken));
        }

        return new GameHashList(listEntries);
    }
}
