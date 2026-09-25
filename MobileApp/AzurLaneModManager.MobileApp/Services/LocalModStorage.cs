using AzurLaneModManager.Core.Mods;

namespace AzurLaneModManager.MobileApp.Services;

/// <summary>
/// Where the synced mods are kept on the phone, in the app's own storage: the same layout as the Api's library (see
/// <see cref="ModFolderLayout"/>), one folder per mod with its files at their game paths relative to <c>AssetBundles</c>
/// and its preview image next to them.
/// </summary>
public static class LocalModStorage
{
    private const string ModLibraryFolderName = "ModLibrary";

    /// <summary>
    /// The folder of a mod (which may not exist yet).
    /// </summary>
    public static string GetModFolder(Mod mod)
    {
        return Path.Combine(FileSystem.AppDataDirectory, ModLibraryFolderName, ModFolderLayout.GetFolderName(mod.Id, mod.Name));
    }

    /// <summary>
    /// Where a mod's file is (or will be) stored. Throws <see cref="InvalidDataException"/> for a path that would leave the
    /// mod's folder.
    /// </summary>
    public static string GetFilePath(Mod mod, ModFile file)
    {
        return Path.Combine(GetModFolder(mod), ModFolderLayout.GetRelativeFilePath(file.TargetPath));
    }

    /// <summary>
    /// The mod's preview image, or null when it is not on the phone (yet).
    /// </summary>
    public static string? FindPreview(Mod mod)
    {
        return ModFolderLayout.FindPreview(GetModFolder(mod));
    }

    public static void DeleteModFolder(Mod mod)
    {
        string modFolder = GetModFolder(mod);

        if (Directory.Exists(modFolder))
            Directory.Delete(modFolder, recursive: true);
    }
}
