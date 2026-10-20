using AzurLaneModManager.AzurLaneFiles;

namespace AzurLaneModManager.Mods;

/// <summary>
/// How a mod is laid out on disk, on the Api and on the phone: all of a mod's files live in one directory of their own,
/// so a mod can be moved as a whole. Inside it the files sit at their game paths relative to the
/// <see cref="AzurLaneFileConstants.AssetBundlesDirectory"/> directory (nothing outside it is of interest), and the preview
/// image and the card image are next to them:
/// <code>
/// Amagi - Throne of Fallen Petals [3f9a12bc]/
///     live2d/tiancheng_cv_2
///     painting/tiancheng_cv_2
///     preview.png
///     card.jpg
/// </code>
/// </summary>
public static class ModDirectoryLayout
{
    /// <summary>
    /// The name of the preview image inside a mod's directory, without an extension.
    /// </summary>
    public const string PreviewFileName = "preview";

    /// <summary>
    /// The name of the card image (see <see cref="Mod.HasCardImage"/>) inside a mod's directory, without an extension.
    /// </summary>
    public const string CardImageFileName = "card";

    /// <summary>
    /// The directory inside a mod's directory where the Api keeps the files of an edit until it is committed. No game file
    /// can have this name as its first directory.
    /// </summary>
    public const string EditDirectoryName = ".edit";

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

    // Not allowed in a file name on Windows; used on every system so a mod directory can be moved between them.
    private static readonly char[] ForbiddenCharacters = ['<', '>', ':', '"', '/', '\\', '|', '?', '*'];

    private static readonly Dictionary<string, string> ExtensionsByContentType = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
    {
        [PngContentType] = PngExtension,
        [JpegContentType] = JpegExtension
    };

    private static readonly Dictionary<string, string> ContentTypesByExtension = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
    {
        [PngExtension] = PngContentType,
        [JpegExtension] = JpegContentType,
        [".jpeg"] = JpegContentType
    };

    /// <summary>
    /// The name of the mod's directory: the mod's name (readable when browsing) and the start of its id (which keeps two
    /// mods with the same name apart and never changes).
    /// </summary>
    public static string GetDirectoryName(Guid modId, string modName) =>
        $"{MakeSafeName(modName)} [{modId.ToString("N")[..ShortIdLength]}]";

    /// <summary>
    /// The path of a mod file inside its mod's directory, from the file's game path ("AssetBundles/live2d/x" gives
    /// "live2d/x").
    /// </summary>
    /// <exception cref="InvalidDataException">
    /// The path would leave the mod's directory, or would be inside its <see cref="EditDirectoryName"/> directory.
    /// </exception>
    public static string GetRelativeFilePath(string targetPath)
    {
        string[] segments = targetPath.Replace('\\', '/').Split('/');

        // Every mod file is in the AssetBundles directory, so it is left out of the paths inside a mod's directory.
        if (segments.Length > 1 && string.Equals(segments[0], AzurLaneFileConstants.AssetBundlesDirectory, StringComparison.OrdinalIgnoreCase))
            segments = segments[1..];

        // A control character (a NUL from a JSON file, say) is no file name on any system.
        if (segments.Any(segment => segment is "" or "." or ".." || segment.Contains(':') || segment.Any(char.IsControl)))
            throw new InvalidDataException($"'{targetPath}' is not a valid path for a mod file.");

        if (string.Equals(segments[0], EditDirectoryName, StringComparison.OrdinalIgnoreCase))
            throw new InvalidDataException($"'{targetPath}' is inside the directory the Api keeps edits in.");

        return string.Join('/', segments);
    }

    /// <summary>
    /// The extension for a preview image of this content type ("image/png" gives ".png").
    /// </summary>
    public static string GetPreviewExtension(string? contentType) =>
        contentType is not null && ExtensionsByContentType.TryGetValue(contentType, out string? extension) ? extension : UnknownImageExtension;

    /// <summary>
    /// The content type of a preview or card image, from its file name.
    /// </summary>
    public static string GetPreviewContentType(string path) =>
        ContentTypesByExtension.GetValueOrDefault(Path.GetExtension(path), BinaryContentType);

    /// <summary>
    /// The preview image inside a mod's directory, or null when there is none.
    /// </summary>
    public static string? FindPreview(string modDirectory) =>
        FindImage(modDirectory, PreviewFileName);

    /// <summary>
    /// The card image inside a mod's directory, or null when there is none.
    /// </summary>
    public static string? FindCardImage(string modDirectory) =>
        FindImage(modDirectory, CardImageFileName);

    /// <summary>
    /// The image named <paramref name="imageFileName"/> (<see cref="PreviewFileName"/> or <see cref="CardImageFileName"/>)
    /// inside a directory, with whatever extension it has, or null when there is none. A download that was not finished
    /// ("preview.png.download") is not the image.
    /// </summary>
    public static string? FindImage(string modDirectory, string imageFileName) =>
        Directory.Exists(modDirectory)
            ? Directory.EnumerateFiles(modDirectory, $"{imageFileName}.*").FirstOrDefault(path => !path.EndsWith(IncompleteDownloadExtension, StringComparison.OrdinalIgnoreCase))
            : null;

    private static string MakeSafeName(string name)
    {
        string safeName = new(name.Select(character => char.IsControl(character) || ForbiddenCharacters.Contains(character) ? ReplacementCharacter : character).ToArray());
        safeName = safeName.Length > MaximumNameLength ? safeName[..MaximumNameLength] : safeName;
        safeName = safeName.TrimEnd('.', ' ').TrimStart();

        return safeName.Length == 0 ? FallbackName : safeName;
    }
}
