namespace AzurLaneModManager.AzurLaneFiles.Files;

/// <summary>
/// A file or directory found inside a directory of Azur Lane files.
/// </summary>
public sealed record AzurLaneFileEntry
{
    /// <summary>
    /// The name of the entry, without its directory.
    /// </summary>
    public string Name { get; }

    /// <summary>
    /// The full path of the entry.
    /// </summary>
    public string FullPath { get; }

    /// <summary>
    /// True for a directory, false for a file.
    /// </summary>
    public bool IsDirectory { get; }

    /// <summary>
    /// Size in bytes.
    /// Only meaningful for files.
    /// </summary>
    public long Length { get; }

    /// <summary>
    /// When the entry was last written.
    /// </summary>
    public DateTimeOffset LastWriteTime { get; }

    public AzurLaneFileEntry(string name, string fullPath, bool isDirectory, long length, DateTimeOffset lastWriteTime)
    {
        Name = name;
        FullPath = fullPath;
        IsDirectory = isDirectory;
        Length = length;
        LastWriteTime = lastWriteTime;
    }
}
