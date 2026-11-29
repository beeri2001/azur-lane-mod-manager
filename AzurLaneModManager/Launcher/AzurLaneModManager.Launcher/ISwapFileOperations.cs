namespace AzurLaneModManager.Launcher;

/// <summary>
/// The file operations a <see cref="ProgramSwapper"/> changes the release directory with.
/// </summary>
public interface ISwapFileOperations
{
    /// <summary>
    /// Copies <paramref name="sourcePath"/> to <paramref name="destinationPath"/>, over a file already there, and returns once the copy is on the disk.
    /// </summary>
    /// <param name="sourcePath">The file to copy.</param>
    /// <param name="destinationPath">Where the copy goes.</param>
    void CopyFile(string sourcePath, string destinationPath);

    /// <summary>
    /// Moves <paramref name="sourcePath"/> to <paramref name="destinationPath"/> in one step, over a file already there.
    /// </summary>
    /// <param name="sourcePath">The file to move.</param>
    /// <param name="destinationPath">Where it goes.</param>
    void MoveFile(string sourcePath, string destinationPath);

    /// <summary>
    /// Moves the directory <paramref name="sourcePath"/>, with everything in it, to <paramref name="destinationPath"/>, which must not exist yet.
    /// </summary>
    /// <param name="sourcePath">The directory to move.</param>
    /// <param name="destinationPath">Where it goes.</param>
    void MoveDirectory(string sourcePath, string destinationPath);

    /// <summary>
    /// Deletes the file <paramref name="path"/>.
    /// </summary>
    /// <param name="path">The file to delete.</param>
    void DeleteFile(string path);

    /// <summary>
    /// Deletes the directory <paramref name="path"/> with everything in it.
    /// </summary>
    /// <param name="path">The directory to delete.</param>
    void DeleteDirectory(string path);
}
