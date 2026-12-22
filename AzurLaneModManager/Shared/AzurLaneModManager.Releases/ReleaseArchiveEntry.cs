namespace AzurLaneModManager.Releases;

/// <summary>
/// A file or directory in a release's archive, whichever format the archive has.
/// </summary>
internal sealed class ReleaseArchiveEntry
{
    private readonly Func<Stream> _open;

    /// <summary>
    /// The path in the archive, with '/' between its parts.
    /// </summary>
    public string Name { get; }

    public ReleaseArchiveEntryKind Kind { get; }

    /// <summary>
    /// The size the archive gives for the content.
    /// </summary>
    public long Length { get; }

    /// <summary>
    /// Whether the archive marks the file as a program; a zip never does.
    /// </summary>
    public bool IsExecutable { get; }

    public ReleaseArchiveEntry(string name, ReleaseArchiveEntryKind kind, long length, bool isExecutable, Func<Stream> open)
    {
        _open = open;
        Name = name;
        Kind = kind;
        Length = length;
        IsExecutable = isExecutable;
    }

    /// <summary>
    /// Opens the content; only while the archive is read and before its next entry is.
    /// </summary>
    public Stream Open() =>
        _open();
}
