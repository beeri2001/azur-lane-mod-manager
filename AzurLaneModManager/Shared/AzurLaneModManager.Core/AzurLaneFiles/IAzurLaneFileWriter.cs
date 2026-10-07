using AzurLaneModManager.Core.AzurLaneFiles.Exceptions;

namespace AzurLaneModManager.Core.AzurLaneFiles;

/// <summary>
/// Changes Azur Lane files. Kept apart from <see cref="IAzurLaneFileReader"/> so the reading side and the
/// writing side can be implemented and used separately. Every failure is reported as an
/// <see cref="AzurLaneFileAccessException"/>.
/// </summary>
public interface IAzurLaneFileWriter
{
    /// <summary>
    /// Writes the content to a file, replacing it if it already exists. A failed write must not leave
    /// a half-written file behind.
    /// </summary>
    /// <exception cref="AzurLaneFileWriteInProgressException">Another write to this exact path is already running.</exception>
    Task WriteAsync(string path, Stream content, CancellationToken cancellationToken = default);

    /// <summary>
    /// Deletes a file, or a directory (only with <paramref name="recursive"/> when it is not empty). Idempotent:
    /// a path that does not exist is left as is and is not an error, since the end state that was asked for
    /// already holds. A non-empty directory with <paramref name="recursive"/> false is still refused.
    /// </summary>
    Task DeleteAsync(string path, bool recursive = false, CancellationToken cancellationToken = default);

    /// <summary>
    /// Creates a directory and any missing parent directories. Idempotent: a directory that already exists
    /// is left as is and is not an error.
    /// </summary>
    Task CreateDirectoryAsync(string path, CancellationToken cancellationToken = default);
}
