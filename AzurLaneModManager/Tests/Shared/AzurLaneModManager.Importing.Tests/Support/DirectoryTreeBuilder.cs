using System.Text;
using AzurLaneModManager.AzurLaneFiles;
using AzurLaneModManager.Tests.Support.Bundles;
using AzurLaneModManager.Tests.Support;

namespace AzurLaneModManager.Importing.Tests.Support;

/// <summary>
/// Builds a scenario's directory tree in its own temporary directory, deleted when disposed.
/// Paths are relative to the root and use "/".
/// </summary>
internal sealed class DirectoryTreeBuilder : IDisposable
{
    private readonly TemporaryDirectory _directory = new TemporaryDirectory();

    public string RootPath => _directory.Path;

    /// <summary>
    /// A bundle: a small Unity bundle without an extension, naming <paramref name="gamePath"/> inside it ("painting/beierfasite_2").
    /// Without one, it names the game directory it is in (the nearest directory above it whose name starts with one, as "spinepainting -New5" does) and its own name.
    /// Its assets name its path, so no two bundles have the same contents.
    /// </summary>
    /// <exception cref="ArgumentException">No <paramref name="gamePath"/> is given, and the bundle is in no game directory.</exception>
    public DirectoryTreeBuilder Bundle(string relativePath, string? gamePath = null)
    {
        string fullPath = GetFullPath(relativePath);
        Directory.CreateDirectory(Path.GetDirectoryName(fullPath)!);
        TestBundleWriter bundle = new TestBundleWriter
        {
            GamePath = gamePath ?? FindGamePath(relativePath),
            ContainerPaths = [$"assets/tests/{relativePath.ToLowerInvariant()}"]
        };
        bundle.Write(fullPath);
        return this;
    }

    /// <summary>
    /// A damaged bundle: the first half of a bundle naming <paramref name="gamePath"/>, as a copy cut short leaves it.
    /// </summary>
    public DirectoryTreeBuilder DamagedBundle(string relativePath, string gamePath)
    {
        Bundle(relativePath, gamePath);
        string fullPath = GetFullPath(relativePath);
        byte[] contents = System.IO.File.ReadAllBytes(fullPath);
        return WriteFile(relativePath, contents[..(contents.Length / 2)]);
    }

    public DirectoryTreeBuilder Image(string relativePath, int size = 100) =>
        WriteFile(relativePath, new byte[size]);

    public DirectoryTreeBuilder Text(string relativePath) =>
        WriteFile(relativePath, Encoding.UTF8.GetBytes("a note"));

    /// <summary>
    /// Any other file, such as an archive.
    /// </summary>
    public DirectoryTreeBuilder File(string relativePath) =>
        WriteFile(relativePath, new byte[8]);

    public DirectoryTreeBuilder EmptyDirectory(string relativePath)
    {
        Directory.CreateDirectory(GetFullPath(relativePath));
        return this;
    }

    public string GetFullPath(string relativePath) =>
        Path.Combine(RootPath, relativePath.Replace('/', Path.DirectorySeparatorChar));

    /// <summary>
    /// The path relative to the root, with "/".
    /// </summary>
    public string GetRelativePath(string fullPath) =>
        Path.GetRelativePath(RootPath, fullPath).Replace(Path.DirectorySeparatorChar, '/');

    /// <summary>
    /// Every file in the tree, relative to the root, with "/".
    /// </summary>
    public IReadOnlyList<string> GetAllFiles()
    {
        IEnumerable<string> query =
            from filePath in Directory.EnumerateFiles(RootPath, "*", SearchOption.AllDirectories)
            select GetRelativePath(filePath);

        List<string> files = query.ToList();
        files.Sort(StringComparer.Ordinal);
        return files;
    }

    public void Dispose() =>
        _directory.Dispose();

    /// <exception cref="ArgumentException">The bundle is in no game directory.</exception>
    private static string FindGamePath(string relativePath)
    {
        string[] parts = relativePath.Split('/');
        for (int index = parts.Length - 2; index >= 0; index--)
        {
            string? gameDirectory = KnownGameDirectories.FindGameDirectoryPrefix(parts[index]);
            if (gameDirectory is not null)
                return $"{gameDirectory}/{parts[^1]}";
        }

        throw new ArgumentException($"'{relativePath}' is in no game directory: give the game path its bundle names.", nameof(relativePath));
    }

    private DirectoryTreeBuilder WriteFile(string relativePath, byte[] contents)
    {
        string fullPath = GetFullPath(relativePath);
        Directory.CreateDirectory(Path.GetDirectoryName(fullPath)!);
        System.IO.File.WriteAllBytes(fullPath, contents);
        return this;
    }
}
