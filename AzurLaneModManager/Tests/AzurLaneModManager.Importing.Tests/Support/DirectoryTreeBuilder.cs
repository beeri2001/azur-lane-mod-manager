using System.Text;
using AzurLaneModManager.Tests.Support;

namespace AzurLaneModManager.Importing.Tests.Support;

/// <summary>
/// Builds a scenario's directory tree in its own temporary directory, deleted when disposed. Paths are relative to the
/// root and use "/".
/// </summary>
internal sealed class DirectoryTreeBuilder : IDisposable
{
    private readonly TemporaryDirectory _directory = new TemporaryDirectory();

    public string RootPath => _directory.Path;

    /// <summary>
    /// A bundle: a file without an extension, holding its own path, so no two bundles have the same contents.
    /// </summary>
    public DirectoryTreeBuilder Bundle(string relativePath) =>
        WriteFile(relativePath, Encoding.UTF8.GetBytes(relativePath));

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

    private DirectoryTreeBuilder WriteFile(string relativePath, byte[] contents)
    {
        string fullPath = GetFullPath(relativePath);
        Directory.CreateDirectory(Path.GetDirectoryName(fullPath)!);
        System.IO.File.WriteAllBytes(fullPath, contents);
        return this;
    }
}
