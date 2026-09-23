using AzurLaneModManager.Core.AzurLaneFiles.Exceptions;

namespace AzurLaneModManager.Core.AzurLaneFiles;

/// <summary>
/// Only lets paths through that are inside one allowed directory. Paths are absolute, use '/', and may not
/// contain '..' or '.' segments, so a path cannot climb out of the allowed directory.
/// </summary>
public sealed class AzurLaneFilePathGuard
{
    private readonly string _allowedRoot;

    /// <param name="allowedRoot">The directory that paths must be inside (or equal to).</param>
    public AzurLaneFilePathGuard(string allowedRoot)
    {
        _allowedRoot = Normalize(allowedRoot);
    }

    /// <summary>
    /// Returns the normalized path when it is the allowed directory or inside it.
    /// </summary>
    /// <exception cref="AzurLaneFilePathNotAllowedException">The path is not acceptable.</exception>
    public string Validate(string path)
    {
        string normalizedPath = Normalize(path);

        bool isAllowed = normalizedPath == _allowedRoot
            || normalizedPath.StartsWith(_allowedRoot + "/", StringComparison.Ordinal);

        if (!isAllowed)
            throw new AzurLaneFilePathNotAllowedException(path, $"outside {_allowedRoot}");

        return normalizedPath;
    }

    /// <summary>
    /// Like <see cref="Validate"/>, but for paths that are about to be written, created or deleted: the allowed
    /// directory itself is refused, only things inside it may be changed.
    /// </summary>
    /// <exception cref="AzurLaneFilePathNotAllowedException">The path is not acceptable.</exception>
    public string ValidateForChange(string path)
    {
        string normalizedPath = Validate(path);

        if (normalizedPath == _allowedRoot)
            throw new AzurLaneFilePathNotAllowedException(path, "the allowed directory itself cannot be changed");

        return normalizedPath;
    }

    private static string Normalize(string path)
    {
        if (string.IsNullOrEmpty(path))
            throw new AzurLaneFilePathNotAllowedException(path ?? string.Empty, "empty path");

        if (path[0] != '/')
            throw new AzurLaneFilePathNotAllowedException(path, "not an absolute path");

        if (path.Contains('\0'))
            throw new AzurLaneFilePathNotAllowedException(path, "contains a null character");

        List<string> segments = new();
        foreach (string segment in path.Split('/'))
        {
            if (segment.Length == 0)
                continue;

            if (segment == "." || segment == "..")
                throw new AzurLaneFilePathNotAllowedException(path, $"contains a '{segment}' segment");

            segments.Add(segment);
        }

        return "/" + string.Join('/', segments);
    }
}
