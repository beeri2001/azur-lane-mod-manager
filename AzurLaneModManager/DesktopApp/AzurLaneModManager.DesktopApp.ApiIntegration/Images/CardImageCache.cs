using AzurLaneModManager.ApiSearch.Discovery;
using AzurLaneModManager.DesktopApp.ApiIntegration.Clients;
using AzurLaneModManager.Mods;

namespace AzurLaneModManager.DesktopApp.ApiIntegration.Images;

/// <summary>
/// The pictures the library's cards show, kept as files in a directory of the app's own: a mod's card image, or its whole preview while it has none, downloaded from
///  the mod server once per revision.
/// A card whose view is built again (filtering, coming back from a mod) reads its file instead of downloading the image again.
/// The files are named by mod, revision and kind, so a changed mod gets a new file; those of older revisions and of mods gone from the library are deleted
///  (<see cref="DeleteAllBut"/>).
/// </summary>
public sealed class CardImageCache
{
    private const string CardImageKind = "card";
    private const string PreviewKind = "preview";
    private const string DownloadExtension = ".download";
    private const string UnknownTypeExtension = ".img";

    private static readonly Dictionary<string, string> ExtensionsByContentType = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
    {
        ["image/png"] = ".png",
        ["image/jpeg"] = ".jpg",
        ["image/webp"] = ".webp",
        ["image/gif"] = ".gif",
        ["image/bmp"] = ".bmp",
    };

    private readonly Lock _downloadsLock = new Lock();
    private readonly Dictionary<string, Task<string>> _downloadsByName = [];
    private readonly string _directoryPath;
    private readonly ModCatalogClient _modCatalogClient;

    public CardImageCache(string directoryPath, ModCatalogClient modCatalogClient)
    {
        _directoryPath = Path.GetFullPath(directoryPath);
        _modCatalogClient = modCatalogClient;
    }

    /// <summary>
    /// The file of <paramref name="mod"/>'s card picture, downloaded from <paramref name="api"/> when this revision's is not kept yet.
    /// Pictures asked for again while they download are downloaded once; <paramref name="cancellationToken"/> stops only this wait, not the download.
    /// </summary>
    /// <exception cref="ArgumentException"><paramref name="mod"/> has no preview.</exception>
    /// <exception cref="HttpRequestException">The mod server could not be reached, or answered with an error.</exception>
    /// <exception cref="OperationCanceledException">The mod server did not answer in time, or <paramref name="cancellationToken"/> was cancelled.</exception>
    /// <exception cref="IOException">The file could not be written.</exception>
    /// <exception cref="UnauthorizedAccessException">The directory may not be written to.</exception>
    public async Task<string> GetAsync(DiscoveredApi api, Mod mod, CancellationToken cancellationToken)
    {
        if (!mod.HasPreviewImage)
            throw new ArgumentException("The mod has no preview, so no card picture.", nameof(mod));

        string name = GetName(mod);
        Uri imageUri = mod.HasCardImage ? _modCatalogClient.GetCardImageUri(api, mod) : _modCatalogClient.GetPreviewUri(api, mod);
        Task<string> download;
        lock (_downloadsLock)
        {
            string? keptPath = FindFile(name);
            if (keptPath is not null)
                return keptPath;

            // Started and added under the lock: the download forgets itself under it too, so it cannot do so before it is added.
            if (!_downloadsByName.TryGetValue(name, out download!))
            {
                download = Task.Run(() => DownloadAsync(imageUri, name));
                _downloadsByName[name] = download;
            }
        }

        return await download.WaitAsync(cancellationToken);
    }

    /// <summary>
    /// Delete every file but the current pictures of <paramref name="keptMods"/>: those of older revisions, of mods no longer in the library, and of downloads cut off.
    /// A file that cannot be deleted now (still open) is left for the next time.
    /// </summary>
    public void DeleteAllBut(IEnumerable<Mod> keptMods)
    {
        if (!Directory.Exists(_directoryPath))
            return;

        IEnumerable<string> keptNameQuery =
            from mod in keptMods
            where mod.HasPreviewImage
            select GetName(mod);

        HashSet<string> keptNames = keptNameQuery.ToHashSet(StringComparer.OrdinalIgnoreCase);
        foreach (string path in Directory.EnumerateFiles(_directoryPath))
        {
            if (!keptNames.Contains(Path.GetFileNameWithoutExtension(path)))
                Delete(path);
        }
    }

    // The picture is written under a name of its own first, so a download cut off never leaves a file that looks kept.
    private async Task<string> DownloadAsync(Uri imageUri, string name)
    {
        string downloadPath = Path.Combine(_directoryPath, $"{Guid.NewGuid():N}{DownloadExtension}");
        string? path = null;
        try
        {
            Directory.CreateDirectory(_directoryPath);

            string? contentType;
            await using (FileStream stream = File.Create(downloadPath))
                contentType = await _modCatalogClient.DownloadImageAsync(imageUri, stream, CancellationToken.None);

            path = Path.Combine(_directoryPath, name + GetExtension(contentType));
            File.Move(downloadPath, path, overwrite: true);
            return path;
        }
        finally
        {
            if (path is null)
                Delete(downloadPath);

            lock (_downloadsLock)
                _downloadsByName.Remove(name);
        }
    }

    private string? FindFile(string name)
    {
        if (!Directory.Exists(_directoryPath))
            return null;

        return Directory.EnumerateFiles(_directoryPath, name + ".*").FirstOrDefault();
    }

    private static string GetName(Mod mod) =>
        $"{mod.Id:N}-{mod.Revision}-{(mod.HasCardImage ? CardImageKind : PreviewKind)}";

    private static string GetExtension(string? contentType) =>
        contentType is not null && ExtensionsByContentType.TryGetValue(contentType, out string? extension) ? extension : UnknownTypeExtension;

    private static void Delete(string path)
    {
        try
        {
            File.Delete(path);
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            // Left for the next time: a leftover in the app's own directory harms nothing.
        }
    }
}
