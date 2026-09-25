namespace AzurLaneModManager.Core.Mods;

/// <summary>
/// How a mod is laid out on disk, on the Api and on the phone: all of a mod's files live in one folder of their own,
/// so a mod can be moved as a whole. Inside it the files sit at their game paths relative to <c>AssetBundles</c> (nothing
/// outside <c>AssetBundles</c> is of interest), and the preview image is next to them:
/// <code>
/// Amagi - Throne of Fallen Petals [3f9a12bc]/
///     live2d/tiancheng_cv_2
///     painting/tiancheng_cv_2
///     preview.png
/// </code>
/// </summary>
public static class ModFolderLayout
{
    /// <summary>
    /// The game folder every mod file is in; it is left out of the paths inside a mod's folder.
    /// </summary>
    public const string AssetBundlesFolder = "AssetBundles";

    /// <summary>
    /// The name of the preview image inside a mod's folder, without an extension.
    /// </summary>
    public const string PreviewFileName = "preview";

    private const string PngContentType = "image/png";
    private const string JpegContentType = "image/jpeg";
    private const string BinaryContentType = "application/octet-stream";
    private const string PngExtension = ".png";
    private const string JpegExtension = ".jpg";
    private const string UnknownImageExtension = ".img";
    private const string IncompleteDownloadExtension = ".download";

    private const int MaximumNameLength = 80;
    private const int ShortIdLength = 8;
    private const string FallbackName = "mod";
    private const char ReplacementCharacter = '_';

    // Not allowed in a file name on Windows; used on every system so a mod folder can be moved between them.
    private static readonly char[] ForbiddenCharacters = ['<', '>', ':', '"', '/', '\\', '|', '?', '*'];

    /// <summary>
    /// The name of the mod's folder: the mod's name (readable when browsing) and the start of its id (which keeps two
    /// mods with the same name apart and never changes).
    /// </summary>
    public static string GetFolderName(Guid modId, string modName)
    {
        return $"{MakeSafeName(modName)} [{modId.ToString("N")[..ShortIdLength]}]";
    }

    /// <summary>
    /// The path of a mod file inside its mod's folder, from the file's game path (<c>AssetBundles/live2d/x</c> gives
    /// <c>live2d/x</c>). Throws <see cref="InvalidDataException"/> for a path that would leave the mod's folder.
    /// </summary>
    public static string GetRelativeFilePath(string targetPath)
    {
        string[] segments = targetPath.Replace('\\', '/').Split('/');

        if (segments.Length > 1 && string.Equals(segments[0], AssetBundlesFolder, StringComparison.OrdinalIgnoreCase))
            segments = segments[1..];

        if (segments.Any(segment => segment is "" or "." or ".." || segment.Contains(':')))
            throw new InvalidDataException($"'{targetPath}' is not a valid path for a mod file.");

        return string.Join('/', segments);
    }

    /// <summary>
    /// The extension for a preview image of this content type (<c>image/png</c> gives <c>.png</c>).
    /// </summary>
    public static string GetPreviewExtension(string? contentType)
    {
        return contentType?.ToLowerInvariant() switch
        {
            PngContentType => PngExtension,
            JpegContentType => JpegExtension,
            _ => UnknownImageExtension
        };
    }

    /// <summary>
    /// The content type of a preview image, from its file name.
    /// </summary>
    public static string GetPreviewContentType(string path)
    {
        return Path.GetExtension(path).ToLowerInvariant() switch
        {
            PngExtension => PngContentType,
            JpegExtension or ".jpeg" => JpegContentType,
            _ => BinaryContentType
        };
    }

    /// <summary>
    /// The preview image inside a mod's folder, or null when there is none.
    /// </summary>
    public static string? FindPreview(string modFolder)
    {
        // A download that was not finished ("preview.png.download") is not a preview.
        return Directory.Exists(modFolder)
            ? Directory.EnumerateFiles(modFolder, $"{PreviewFileName}.*").FirstOrDefault(path => !path.EndsWith(IncompleteDownloadExtension, StringComparison.OrdinalIgnoreCase))
            : null;
    }

    private static string MakeSafeName(string name)
    {
        string safeName = new(name.Select(character => char.IsControl(character) || ForbiddenCharacters.Contains(character) ? ReplacementCharacter : character).ToArray());
        safeName = safeName.Length > MaximumNameLength ? safeName[..MaximumNameLength] : safeName;
        safeName = safeName.TrimEnd('.', ' ').TrimStart();

        return safeName.Length == 0 ? FallbackName : safeName;
    }
}
