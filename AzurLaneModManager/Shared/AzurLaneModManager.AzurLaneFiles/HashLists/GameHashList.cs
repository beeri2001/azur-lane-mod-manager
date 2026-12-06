namespace AzurLaneModManager.AzurLaneFiles.HashLists;

/// <summary>
/// The game's own record of its files, from all of its hash lists together (see <see cref="GameHashListReader"/>): what tells the game's own files from modded ones.
/// The game rewrites the lists each time it starts, so they fit the game version on that phone.
/// </summary>
public sealed class GameHashList
{
    private readonly Dictionary<string, GameHashListEntry> _entriesByTargetPath;

    /// <summary>
    /// How many files the lists name.
    /// </summary>
    public int Count => _entriesByTargetPath.Count;

    public GameHashList(IEnumerable<GameHashListEntry> entries)
    {
        _entriesByTargetPath = new Dictionary<string, GameHashListEntry>(StringComparer.Ordinal);

        foreach (GameHashListEntry entry in entries)
            _entriesByTargetPath[entry.TargetPath] = entry;
    }

    /// <summary>
    /// Whether the lists name a file at this path, whatever its size.
    /// </summary>
    /// <param name="targetPath">The path relative to the game's files root, as a mod file's target path is.</param>
    public bool IsListed(string targetPath) =>
        _entriesByTargetPath.ContainsKey(targetPath);

    /// <summary>
    /// Whether a file of this size at this path is the game's own, going by its size alone: the lists name the path with this size.
    /// A file the lists do not name, or name with another size, is not the game's own.
    /// A modded file of exactly the original size counts as the game's own here; only <see cref="IsGameOwnFile"/> tells it apart.
    /// </summary>
    /// <param name="targetPath">The path relative to the game's files root, as a mod file's target path is.</param>
    /// <param name="length">The file's size in bytes.</param>
    public bool IsGameOwnSize(string targetPath, long length) =>
        _entriesByTargetPath.TryGetValue(targetPath, out GameHashListEntry? entry) && entry.Length == length;

    /// <summary>
    /// Whether a file at this path, with this size and MD5, is the game's own: the lists name the path with this size and this MD5.
    /// </summary>
    /// <param name="targetPath">The path relative to the game's files root, as a mod file's target path is.</param>
    /// <param name="length">The file's size in bytes.</param>
    /// <param name="md5">The file's MD5 as hex, in either case.</param>
    public bool IsGameOwnFile(string targetPath, long length, string md5) =>
        _entriesByTargetPath.TryGetValue(targetPath, out GameHashListEntry? entry)
        && entry.Length == length
        && string.Equals(entry.Md5, md5, StringComparison.OrdinalIgnoreCase);
}
