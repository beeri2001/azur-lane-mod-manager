using AzurLaneModManager.Core.AzurLaneFiles.Exceptions;

namespace AzurLaneModManager.Core.AzurLaneFiles;

/// <summary>
/// Changes Azur Lane files. Declared ahead of its implementation so the reading side and the writing side
/// can grow separately; nothing implements it yet. Every failure is reported as an
/// <see cref="AzurLaneFileAccessException"/>.
/// </summary>
public interface IAzurLaneFileWriter
{
    /// <summary>
    /// Writes the content to a file, replacing it if it already exists. A failed write must not leave
    /// a half-written file behind.
    /// </summary>
    Task WriteAsync(string path, Stream content, CancellationToken cancellationToken = default);

    /// <summary>
    /// Deletes a file, or a directory (only with <paramref name="recursive"/> when it is not empty).
    /// </summary>
    Task DeleteAsync(string path, bool recursive = false, CancellationToken cancellationToken = default);

    /// <summary>
    /// Creates a directory and any missing parent directories.
    /// </summary>
    Task CreateDirectoryAsync(string path, CancellationToken cancellationToken = default);
}
