using AzurLaneModManager.Bundles.Pictures;


namespace AzurLaneModManager.DesktopApp.Storage;

/// <summary>
/// The previews created from mods' bundles for mods imported without one, as PNG files in a directory of the app's own,
/// each written under a name of its own (the proposal's id and a new one: a proposal checked again can be reviewed twice,
/// and the two reviews' files must not meet). A created preview is the mod's preview from then on: its upload sends it,
/// and a failed upload keeps it for the next one. It goes once the mod is uploaded, its failed upload is forgotten, or its
/// review is cancelled or followed by another without an upload; what is left over (a mod left out of an upload, a
/// review open when the app closed) goes at the next start (<see cref="DeleteUnused"/>).
/// </summary>
public sealed class CreatedPreviewStorage
{
    private const string Extension = ".png";

    private readonly string _directoryPath;
    private readonly PngWriter _pngWriter;

    public CreatedPreviewStorage(string directoryPath, PngWriter pngWriter)
    {
        _directoryPath = Path.GetFullPath(directoryPath);
        _pngWriter = pngWriter;
    }

    /// <summary>
    /// Write <paramref name="picture"/> as a created preview of the proposal <paramref name="proposedModId"/>, and give
    /// its path. A file only partly written is deleted again.
    /// </summary>
    /// <exception cref="IOException">The file could not be written.</exception>
    /// <exception cref="UnauthorizedAccessException">The directory may not be written to.</exception>
    public string Write(Guid proposedModId, UnityPicture picture)
    {
        Directory.CreateDirectory(_directoryPath);
        string path = Path.Combine(_directoryPath, $"{proposedModId:N}-{Guid.NewGuid():N}{Extension}");
        try
        {
            using FileStream stream = File.Create(path);
            _pngWriter.Write(picture, stream);
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            Delete(path);
            throw;
        }

        return path;
    }

    /// <summary>
    /// Whether <paramref name="path"/> is a file of this storage, written by <see cref="Write"/>.
    /// </summary>
    public bool Contains(string path) =>
        string.Equals(Path.GetDirectoryName(Path.GetFullPath(path)), _directoryPath, StringComparison.OrdinalIgnoreCase);

    /// <summary>
    /// Delete <paramref name="path"/> when it is a file of this storage; any other path is left alone. A file that cannot
    /// be deleted now (still open) is left for <see cref="DeleteUnused"/>.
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
    /// Delete every file written before <paramref name="writtenBeforeUtc"/> but those at <paramref name="keptPaths"/>
    /// (the failed uploads' previews): what earlier runs left. A file written since may belong to a review that is open.
    /// </summary>
    public void DeleteUnused(IReadOnlyCollection<string> keptPaths, DateTime writtenBeforeUtc)
    {
        if (!Directory.Exists(_directoryPath))
            return;

        HashSet<string> kept = new HashSet<string>(keptPaths.Select(Path.GetFullPath), StringComparer.OrdinalIgnoreCase);
        foreach (string path in Directory.EnumerateFiles(_directoryPath, "*" + Extension))
        {
            if (!kept.Contains(Path.GetFullPath(path)) && File.GetLastWriteTimeUtc(path) < writtenBeforeUtc)
                Delete(path);
        }
    }
}
