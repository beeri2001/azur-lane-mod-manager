using AzurLaneModManager.Importing.Scanning;

namespace AzurLaneModManager.Importing.Models.Scanning;

/// <summary>
/// A file found by the <see cref="DirectoryScanner"/>.
/// </summary>
internal sealed class ScannedFile
{
    internal string Path { get; }

    internal string Name { get; }

    internal FileKind Kind { get; }

    internal long Length { get; }

    internal ScannedFile(string path, string name, FileKind kind, long length)
    {
        Path = path;
        Name = name;
        Kind = kind;
        Length = length;
    }
}
