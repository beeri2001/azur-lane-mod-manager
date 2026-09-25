namespace AzurLaneModManager.MobileApp.Services;

/// <summary>
/// Where the synced mod files and preview images are kept on the phone, in the app's own storage. A preview is named
/// after its mod and a mod file after the file's id, which never changes (the same scheme the Api uses).
/// </summary>
public static class LocalModStorage
{
    private const string PreviewsFolder = "Previews";
    private const string ModFilesFolder = "ModFiles";

    public static string GetPreviewPath(Guid modId) => Path.Combine(FileSystem.AppDataDirectory, PreviewsFolder, modId.ToString("N"));

    public static string GetFilePath(Guid fileId) => Path.Combine(FileSystem.AppDataDirectory, ModFilesFolder, fileId.ToString("N"));
}
