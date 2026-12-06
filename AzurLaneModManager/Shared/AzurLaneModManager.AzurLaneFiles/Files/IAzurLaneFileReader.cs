using AzurLaneModManager.AzurLaneFiles.Exceptions;

namespace AzurLaneModManager.AzurLaneFiles.Files;

/// <summary>
/// Reads Azur Lane files.
/// Implementations decide how the files are reached (for example through Shizuku).
/// Every failure is reported as an <see cref="AzurLaneFileAccessException"/>.
/// </summary>
public interface IAzurLaneFileReader
{
    /// <summary>
    /// Whether a file or directory exists at the path.
    /// </summary>
    /// <exception cref="AzurLaneFilePathNotAllowedException">The path is outside the allowed area.</exception>
    /// <exception cref="AzurLaneFileAccessUnavailableException">The files cannot be reached right now.</exception>
    /// <exception cref="AzurLaneFileOperationFailedException">The check itself failed.</exception>
    Task<bool> ExistsAsync(string path, CancellationToken cancellationToken = default);

    /// <summary>
    /// Whether a directory exists at the path.
    /// </summary>
    /// <exception cref="AzurLaneFilePathNotAllowedException">The path is outside the allowed area.</exception>
    /// <exception cref="AzurLaneFileAccessUnavailableException">The files cannot be reached right now.</exception>
    /// <exception cref="AzurLaneFileOperationFailedException">The check itself failed.</exception>
    Task<bool> DirectoryExistsAsync(string path, CancellationToken cancellationToken = default);

    /// <summary>
    /// Lists the files and directories directly inside a directory (not recursive).
    /// </summary>
    /// <exception cref="AzurLaneFilePathNotAllowedException">The path is outside the allowed area.</exception>
    /// <exception cref="AzurLaneFileAccessUnavailableException">The files cannot be reached right now.</exception>
    /// <exception cref="AzurLaneFileNotFoundException">The directory does not exist.</exception>
    /// <exception cref="AzurLaneFilePermissionDeniedException">The directory cannot be read.</exception>
    /// <exception cref="AzurLaneFileOperationFailedException">The listing failed for another reason.</exception>
    Task<IReadOnlyList<AzurLaneFileEntry>> ListAsync(string directoryPath, CancellationToken cancellationToken = default);

    /// <summary>
    /// Lists every file under a directory, in its subdirectories too, in one go; the directories themselves are not listed.
    /// Each entry's <see cref="AzurLaneFileEntry.Name"/> is the file's own name, and its <see cref="AzurLaneFileEntry.FullPath"/> the whole path.
    /// </summary>
    /// <exception cref="AzurLaneFilePathNotAllowedException">The path is outside the allowed area.</exception>
    /// <exception cref="AzurLaneFileAccessUnavailableException">The files cannot be reached right now.</exception>
    /// <exception cref="AzurLaneFileNotFoundException">The directory does not exist.</exception>
    /// <exception cref="AzurLaneFilePermissionDeniedException">The directory cannot be read.</exception>
    /// <exception cref="AzurLaneFileOperationFailedException">The listing failed for another reason.</exception>
    Task<IReadOnlyList<AzurLaneFileEntry>> ListFilesInTreeAsync(string directoryPath, CancellationToken cancellationToken = default);

    /// <summary>
    /// Opens a file for reading.
    /// The returned stream must be disposed.
    /// Problems that only show up while reading (for example the file disappearing) are thrown from the stream's read methods.
    /// </summary>
    /// <exception cref="AzurLaneFilePathNotAllowedException">The path is outside the allowed area.</exception>
    /// <exception cref="AzurLaneFileAccessUnavailableException">The files cannot be reached right now.</exception>
    /// <exception cref="AzurLaneFileNotFoundException">The file does not exist (thrown when reading).</exception>
    /// <exception cref="AzurLaneFilePermissionDeniedException">The file cannot be read (thrown when reading).</exception>
    /// <exception cref="AzurLaneFileOperationFailedException">Reading failed for another reason.</exception>
    Task<Stream> OpenReadAsync(string path, CancellationToken cancellationToken = default);

    /// <summary>
    /// Hashes files where they are, so only their hashes are read back, not their content.
    /// A file that is not there is left out of the result.
    /// </summary>
    /// <returns>Each file's hash in lowercase hex, by its path as given in <paramref name="paths"/>.</returns>
    /// <exception cref="AzurLaneFilePathNotAllowedException">A path is outside the allowed area.</exception>
    /// <exception cref="AzurLaneFileAccessUnavailableException">The files cannot be reached right now.</exception>
    /// <exception cref="AzurLaneFilePermissionDeniedException">A file cannot be read.</exception>
    /// <exception cref="AzurLaneFileOperationFailedException">Hashing failed for another reason.</exception>
    Task<IReadOnlyDictionary<string, string>> HashFilesAsync(IReadOnlyCollection<string> paths, AzurLaneFileHashAlgorithm algorithm,
        CancellationToken cancellationToken = default);
}
