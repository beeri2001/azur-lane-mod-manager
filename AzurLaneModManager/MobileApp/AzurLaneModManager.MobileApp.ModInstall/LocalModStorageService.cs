using AzurLaneModManager.Core.Mods;

namespace AzurLaneModManager.MobileApp.ModInstall;

/// <summary>
/// Where the synced mods are kept on the phone, in the app's own storage: the same layout as the Api's library (see
/// <see cref="ModDirectoryLayout"/>), one directory per mod with its files at their game paths relative to AssetBundles and
/// its preview image next to them. The one difference is the preview's name: once shown, it carries the time it was
/// noticed (preview.638...png, see <see cref="StampPreview"/>), so a replaced preview is a different file to the image
/// cache.
/// </summary>
public sealed class LocalModStorageService
{
    private readonly string _modLibraryDirectory;

    /// <param name="modLibraryDirectory">The directory that holds one directory per mod.</param>
    public LocalModStorageService(string modLibraryDirectory)
    {
        _modLibraryDirectory = modLibraryDirectory;
    }

    /// <summary>
    /// The directory of a mod (which may not exist yet).
    /// </summary>
    public string GetModDirectory(Mod mod) =>
        Path.Combine(_modLibraryDirectory, ModDirectoryLayout.GetDirectoryName(mod.Id, mod.Name));

    /// <summary>
    /// Where a mod's file is (or will be) stored.
    /// </summary>
    /// <exception cref="InvalidDataException">The path would leave the mod's directory.</exception>
    public string GetFilePath(Mod mod, ModFile file) =>
        Path.Combine(GetModDirectory(mod), ModDirectoryLayout.GetRelativeFilePath(file.TargetPath));

    /// <summary>
    /// Whether every file of the mod is on the phone in full (the size the catalog says). A mod with a file whose path is
    /// invalid is not fully present.
    /// </summary>
    public bool IsFullyPresent(Mod mod)
    {
        try
        {
            return mod.Files.All(file => IsPresent(mod, file));
        }
        catch (InvalidDataException)
        {
            return false;
        }
    }

    /// <summary>
    /// The mod's preview image, or null when it is not on the phone (yet).
    /// </summary>
    public string? FindPreview(Mod mod) =>
        ModDirectoryLayout.FindPreview(GetModDirectory(mod));

    /// <summary>
    /// Give a preview that was just downloaded (preview.png) a name with the time it was noticed, preview.(UTC ticks).png.
    /// The phone's image cache is keyed by the file path, so a replaced preview needs a new path, or the old picture keeps
    /// showing. A preview that has such a name already is left alone.
    /// </summary>
    public void StampPreview(Mod mod)
    {
        string? preview = FindPreview(mod);

        if (preview is null || Path.GetFileNameWithoutExtension(preview) != ModDirectoryLayout.PreviewFileName)
            return;

        File.Move(preview, Path.Combine(GetModDirectory(mod), $"{ModDirectoryLayout.PreviewFileName}.{DateTime.UtcNow.Ticks}{Path.GetExtension(preview)}"));
    }

    public void DeleteModDirectory(Mod mod)
    {
        string modDirectory = GetModDirectory(mod);

        if (Directory.Exists(modDirectory))
            Directory.Delete(modDirectory, recursive: true);
    }

    private bool IsPresent(Mod mod, ModFile file)
    {
        FileInfo localFile = new FileInfo(GetFilePath(mod, file));

        return localFile.Exists && localFile.Length == file.ContentLength;
    }
}
