using AzurLaneModManager.ApiContract.StaleDirectories;


namespace AzurLaneModManager.Api.Storage;

/// <summary>
/// A directory directly inside the mod library that no mod in the catalog points to, and that nothing has written to for a while (see
///  <see cref="ModLibraryStorage.StaleAfter"/>): what an interrupted import or remove leaves behind.
/// </summary>
public sealed class StaleDirectory
{
    public string FullPath { get; }

    public int FileCount { get; }

    public long TotalBytes { get; }

    public StaleDirectory(string fullPath, int fileCount, long totalBytes)
    {
        FullPath = fullPath;
        FileCount = fileCount;
        TotalBytes = totalBytes;
    }

    /// <summary>
    /// What the Api tells its callers about the directory: its name, not the server's path.
    /// </summary>
    public StaleDirectoryInfo ToInfo() =>
        new StaleDirectoryInfo
        {
            Name = Path.GetFileName(FullPath),
            FileCount = FileCount,
            TotalBytes = TotalBytes
        };
}
