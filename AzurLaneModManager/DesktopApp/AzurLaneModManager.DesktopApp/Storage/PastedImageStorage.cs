namespace AzurLaneModManager.DesktopApp.Storage;

/// <summary>
/// The pictures pasted from the clipboard as a mod's preview, as PNG files in a directory of the app's own, until the
/// edit they belong to no longer needs them. The edit reads its preview from a file when it is saved, as it does for a
/// chosen one.
/// </summary>
public sealed class PastedImageStorage
{
    private const string Extension = ".png";

    private readonly string _directoryPath;

    public PastedImageStorage(string directoryPath)
    {
        _directoryPath = Path.GetFullPath(directoryPath);
    }

    /// <summary>
    /// Write <paramref name="pngFile"/> as a new file, and give its path.
    /// </summary>
    /// <exception cref="IOException">The file could not be written.</exception>
    /// <exception cref="UnauthorizedAccessException">The directory may not be written to.</exception>
    public async Task<string> WriteAsync(byte[] pngFile)
    {
        Directory.CreateDirectory(_directoryPath);
        string path = Path.Combine(_directoryPath, Guid.NewGuid().ToString("N") + Extension);
        await File.WriteAllBytesAsync(path, pngFile);

        return path;
    }

    /// <summary>
    /// Whether <paramref name="path"/> is a file of this storage, written by <see cref="WriteAsync"/>.
    /// </summary>
    public bool Contains(string path) =>
        string.Equals(Path.GetDirectoryName(Path.GetFullPath(path)), _directoryPath, StringComparison.OrdinalIgnoreCase);

    /// <summary>
    /// Delete <paramref name="path"/> when it is a file of this storage; any other path is left alone. A file that cannot
    /// be deleted now (still open) is left for <see cref="DeleteAll"/>.
    /// </summary>
    public void Delete(string path)
    {
        if (!Contains(path))
            return;

        try
        {
            File.Delete(path);
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            // Left for the next start: a leftover in the app's own directory harms nothing.
        }
    }

    /// <summary>
    /// Delete every file left from an earlier run (the app closed while an edit still had a pasted preview).
    /// </summary>
    public void DeleteAll()
    {
        if (!Directory.Exists(_directoryPath))
            return;

        foreach (string path in Directory.EnumerateFiles(_directoryPath, "*" + Extension))
            Delete(path);
    }
}
