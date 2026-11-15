using AzurLaneModManager.Mods.Directories;
using AzurLaneModManager.Mods.Files;
using AzurLaneModManager.Mods;

namespace AzurLaneModManager.MobileApp.ModInstall;

/// <summary>
/// Where the synced mods are kept on the phone, in the app's own storage: the same layout as the Api's library (see <see cref="ModDirectoryLayout"/>), one
///  directory per mod with its files at their game paths relative to AssetBundles and its preview image and card image next to them.
/// The one difference is the images' names: once shown, they carry the time they were noticed (preview.638...png, card.638...jpg, see <see cref="StampImages"/>),
///  so a replaced image is a different file to the image cache.
/// </summary>
public sealed class LocalModStorage
{
    private readonly string _modLibraryDirectory;
    private readonly ModDirectoryLayout _modDirectoryLayout;

    /// <param name="modLibraryDirectory">The directory that holds one directory per mod.</param>
    /// <param name="modDirectoryLayout">How a mod's directory is laid out.</param>
    public LocalModStorage(string modLibraryDirectory, ModDirectoryLayout modDirectoryLayout)
    {
        _modLibraryDirectory = modLibraryDirectory;
        _modDirectoryLayout = modDirectoryLayout;
    }

    /// <summary>
    /// The directory of a mod (which may not exist yet).
    /// </summary>
    public string GetModDirectory(Mod mod) =>
        Path.Combine(_modLibraryDirectory, _modDirectoryLayout.GetDirectoryName(mod.Id, mod.Name));

    /// <summary>
    /// Where a mod's file is (or will be) stored.
    /// </summary>
    /// <exception cref="InvalidDataException">The path would leave the mod's directory.</exception>
    public string GetFilePath(Mod mod, ModFile file) =>
        Path.Combine(GetModDirectory(mod), _modDirectoryLayout.GetRelativeFilePath(file.TargetPath));

    /// <summary>
    /// Whether every file of the mod is on the phone in full (the size the catalog says).
    /// A mod with a file whose path is invalid is not fully present.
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
        _modDirectoryLayout.FindPreview(GetModDirectory(mod));

    /// <summary>
    /// The mod's card image (see <see cref="Mod.HasCardImage"/>), or null when it is not on the phone (yet).
    /// </summary>
    public string? FindCardImage(Mod mod) =>
        _modDirectoryLayout.FindCardImage(GetModDirectory(mod));

    /// <summary>
    /// Give a preview or a card image that was just downloaded (preview.png, card.jpg) a name with the time it was noticed, preview.(UTC ticks).png.
    /// The phone's image cache is keyed by the file path, so a replaced image needs a new path, or the old picture keeps showing.
    /// An image that has such a name already is left alone.
    /// </summary>
    public void StampImages(Mod mod)
    {
        StampImage(mod, ModDirectoryNames.PreviewFileName);
        StampImage(mod, ModDirectoryNames.CardImageFileName);
    }

    public void DeleteModDirectory(Mod mod)
    {
        string modDirectory = GetModDirectory(mod);

        if (Directory.Exists(modDirectory))
            Directory.Delete(modDirectory, recursive: true);
    }

    private void StampImage(Mod mod, string imageFileName)
    {
        string modDirectory = GetModDirectory(mod);
        string? image = _modDirectoryLayout.FindImage(modDirectory, imageFileName);

        if (image is null || Path.GetFileNameWithoutExtension(image) != imageFileName)
            return;

        File.Move(image, Path.Combine(modDirectory, $"{imageFileName}.{DateTime.UtcNow.Ticks}{Path.GetExtension(image)}"));
    }

    private bool IsPresent(Mod mod, ModFile file)
    {
        FileInfo localFile = new FileInfo(GetFilePath(mod, file));

        return localFile.Exists && localFile.Length == file.ContentLength;
    }
}
