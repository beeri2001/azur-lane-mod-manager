namespace AzurLaneModManager.Launcher;

/// <summary>
/// The swap's file operations on the disk.
/// </summary>
public sealed class DiskSwapFileOperations : ISwapFileOperations
{
    // The disk keeps a rename through a power cut, but not always the data of a file just written: a copy is flushed before the swap counts on it.
    public void CopyFile(string sourcePath, string destinationPath)
    {
        using (FileStream source = new FileStream(sourcePath, FileMode.Open, FileAccess.Read, FileShare.Read))
        using (FileStream destination = new FileStream(destinationPath, FileMode.Create, FileAccess.Write, FileShare.None))
        {
            source.CopyTo(destination);
            destination.Flush(flushToDisk: true);
        }
    }

    public void MoveFile(string sourcePath, string destinationPath) =>
        File.Move(sourcePath, destinationPath, overwrite: true);

    public void MoveDirectory(string sourcePath, string destinationPath) =>
        Directory.Move(sourcePath, destinationPath);

    public void DeleteFile(string path) =>
        File.Delete(path);

    public void DeleteDirectory(string path) =>
        Directory.Delete(path, recursive: true);
}
