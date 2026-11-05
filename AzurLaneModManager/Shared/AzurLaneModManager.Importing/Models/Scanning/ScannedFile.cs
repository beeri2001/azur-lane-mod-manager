using AzurLaneModManager.Bundles.Identity;
using AzurLaneModManager.Importing.Scanning;

namespace AzurLaneModManager.Importing.Models.Scanning;

/// <summary>
/// A file found by the <see cref="DirectoryScanner"/>; a bundle also with what reading it gave
/// (<see cref="ScannedBundleReader"/>).
/// </summary>
internal sealed class ScannedFile
{
    internal string Path { get; }

    internal string Name { get; }

    internal FileKind Kind { get; }

    internal long Length { get; }

    /// <summary>
    /// What reading the file as a bundle gave; null until it is read, and for a file that is not of
    /// <see cref="FileKind.Bundle"/>.
    /// </summary>
    internal UnityBundleReading? BundleReading { get; }

    /// <summary>
    /// The game directory the bundle names inside it, in lower case; null unless <see cref="IsUsableBundle"/>.
    /// </summary>
    internal string? GameDirectory { get; }

    /// <summary>
    /// The file name the bundle names inside it, its name in the game; null unless <see cref="IsUsableBundle"/>.
    /// </summary>
    internal string? GameFileName { get; }

    /// <summary>
    /// Whether the file was read as a bundle that names a game path (a game directory and a file name), so it can be one
    /// of a mod's game files.
    /// </summary>
    internal bool IsUsableBundle => GameFileName is not null;

    internal ScannedFile(string path, string name, FileKind kind, long length, UnityBundleReading? bundleReading = null)
    {
        Path = path;
        Name = name;
        Kind = kind;
        Length = length;
        BundleReading = bundleReading;

        // A game path is a game directory and a file name; a bundle that names anything else is no game file.
        string? gamePath = bundleReading?.Identity?.GamePath;
        int separatorIndex = gamePath?.LastIndexOf('/') ?? -1;
        if (gamePath is not null && separatorIndex > 0 && separatorIndex < gamePath.Length - 1)
        {
            GameDirectory = gamePath[..separatorIndex].ToLowerInvariant();
            GameFileName = gamePath[(separatorIndex + 1)..];
        }
    }

    /// <summary>
    /// The same file, with what reading it as a bundle gave.
    /// </summary>
    internal ScannedFile WithBundleReading(UnityBundleReading bundleReading) =>
        new ScannedFile(Path, Name, Kind, Length, bundleReading);
}
