using AzurLaneModManager.Core.Mods;
using Microsoft.Maui.Storage;

namespace AzurLaneModManager.MobileApp.ModInstall;

/// <summary>
/// Where the synced mods are kept on the phone, in the app's own storage: the same layout as the Api's library (see
/// <see cref="ModFolderLayout"/>), one folder per mod with its files at their game paths relative to <c>AssetBundles</c>
/// and its preview image next to them. The one difference is the preview's name: once shown, it carries the time it was noticed
/// (<c>preview.638...png</c>, see <see cref="StampPreview"/>), so a replaced preview is a different file to the image cache.
/// </summary>
public static class LocalModStorage
{
    private const string ModLibraryFolderName = "ModLibrary";

    /// <summary>
    /// The folder of a mod (which may not exist yet).
    /// </summary>
    public static string GetModFolder(Mod mod) =>
        Path.Combine(FileSystem.AppDataDirectory, ModLibraryFolderName, ModFolderLayout.GetFolderName(mod.Id, mod.Name));

    /// <summary>
    /// Where a mod's file is (or will be) stored.
    /// </summary>
    /// <exception cref="InvalidDataException">The path would leave the mod's folder.</exception>
    public static string GetFilePath(Mod mod, ModFile file) =>
        Path.Combine(GetModFolder(mod), ModFolderLayout.GetRelativeFilePath(file.TargetPath));

    /// <summary>
    /// Whether every file of the mod is on the phone in full (the size the catalog says). A mod with a file whose path is invalid
    /// is not fully present.
    /// </summary>
    public static bool IsFullyPresent(Mod mod)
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
    public static string? FindPreview(Mod mod) =>
        ModFolderLayout.FindPreview(GetModFolder(mod));

    /// <summary>
    /// Give a preview that was just downloaded (<c>preview.png</c>) a name with the time it was noticed,
    /// <c>preview.&lt;UTC ticks&gt;.png</c>. The phone's image cache is keyed by the file path, so a replaced preview needs a new
    /// path, or the old picture keeps showing. A preview that has such a name already is left alone.
    /// </summary>
    public static void StampPreview(Mod mod)
    {
        string? preview = FindPreview(mod);

        if (preview is null || Path.GetFileNameWithoutExtension(preview) != ModFolderLayout.PreviewFileName)
            return;

        File.Move(preview, Path.Combine(GetModFolder(mod), $"{ModFolderLayout.PreviewFileName}.{DateTime.UtcNow.Ticks}{Path.GetExtension(preview)}"));
    }

    private static bool IsPresent(Mod mod, ModFile file)
    {
        FileInfo localFile = new(GetFilePath(mod, file));

        return localFile.Exists && localFile.Length == file.ContentLength;
    }

    public static void DeleteModFolder(Mod mod)
    {
        string modFolder = GetModFolder(mod);

        if (Directory.Exists(modFolder))
            Directory.Delete(modFolder, recursive: true);
    }
}
