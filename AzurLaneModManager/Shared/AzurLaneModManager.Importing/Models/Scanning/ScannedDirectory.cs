using AzurLaneModManager.Importing.Scanning;

namespace AzurLaneModManager.Importing.Models.Scanning;

/// <summary>
/// A directory found by the <see cref="DirectoryScanner"/>, with everything under it.
/// Its subdirectories and files are ordered by name (ordinal).
/// </summary>
internal sealed class ScannedDirectory
{
    internal string Path { get; }

    internal string Name { get; }

    internal IReadOnlyList<ScannedDirectory> Directories { get; }

    internal IReadOnlyList<ScannedFile> Files { get; }

    /// <summary>
    /// Whether there is any file in this directory or anywhere under it.
    /// </summary>
    internal bool HasAnyFileRecursive { get; }

    /// <summary>
    /// Whether there is a bundle in this directory or anywhere under it.
    /// </summary>
    internal bool HasAnyBundleRecursive { get; }

    internal ScannedDirectory(string path, string name, IReadOnlyList<ScannedDirectory> directories, IReadOnlyList<ScannedFile> files)
    {
        Path = path;
        Name = name;
        Directories = directories;
        Files = files;

        HasAnyFileRecursive = files.Count > 0 || directories.Any(directory => directory.HasAnyFileRecursive);
        HasAnyBundleRecursive = files.Any(file => file.Kind == FileKind.Bundle) || directories.Any(directory => directory.HasAnyBundleRecursive);
    }

    /// <summary>
    /// The directories at any depth under this one that have a bundle in them or under them, each before those under it.
    /// </summary>
    internal IEnumerable<ScannedDirectory> EnumerateInnerDirectoriesWithBundles()
    {
        foreach (ScannedDirectory directory in Directories)
        {
            if (!directory.HasAnyBundleRecursive)
                continue;

            yield return directory;

            foreach (ScannedDirectory innerDirectory in directory.EnumerateInnerDirectoriesWithBundles())
                yield return innerDirectory;
        }
    }

    /// <summary>
    /// The directories under this one without any bundle under them, each nearest this one: not those inside one of them.
    /// </summary>
    internal IEnumerable<ScannedDirectory> EnumerateInnerDirectoriesWithoutBundles()
    {
        foreach (ScannedDirectory directory in Directories)
        {
            if (!directory.HasAnyBundleRecursive)
            {
                yield return directory;
                continue;
            }

            foreach (ScannedDirectory innerDirectory in directory.EnumerateInnerDirectoriesWithoutBundles())
                yield return innerDirectory;
        }
    }
}
