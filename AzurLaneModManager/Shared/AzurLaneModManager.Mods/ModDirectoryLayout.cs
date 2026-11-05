using AzurLaneModManager.AzurLaneFiles;

namespace AzurLaneModManager.Mods;

/// <summary>
/// How a mod is laid out on disk, on the Api and on the phone: all of a mod's files live in one directory of their own,
/// so a mod can be moved as a whole. Inside it the files sit at their game paths relative to the
/// <see cref="AzurLaneFileConstants.AssetBundlesDirectory"/> directory (nothing outside it is of interest), and the preview
/// image and the card image are next to them, and the unused files in a directory of their own:
/// <code>
/// Amagi - Throne of Fallen Petals [3f9a12bc]/
///     live2d/tiancheng_cv_2
///     painting/tiancheng_cv_2
///     preview.png
///     card.jpg
///     unused/readme.txt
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

    /// <summary>
    /// The directory inside a mod's directory that holds its unused files (see <see cref="ModUnusedFile"/>), each at its
    /// path inside it; the same in the library and in an exported mod. No game file can have this name as its first
    /// directory.
    /// </summary>
    public const string UnusedDirectoryName = "unused";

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

    // Device names Windows does not allow as a file name, also with an extension ("CON.txt").
    private static readonly HashSet<string> ReservedNames = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
    {
        "CON", "PRN", "AUX", "NUL",
        "COM1", "COM2", "COM3", "COM4", "COM5", "COM6", "COM7", "COM8", "COM9",
        "LPT1", "LPT2", "LPT3", "LPT4", "LPT5", "LPT6", "LPT7", "LPT8", "LPT9"
    };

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
        $"{CreateSafeName(modName)} [{modId.ToString("N")[..ShortIdLength]}]";

    /// <summary>
    /// <paramref name="name"/> as a directory name that every system takes: the characters Windows does not allow in a
    /// file name replaced, cut to a readable length, without trailing dots or spaces ("mod" for a name with nothing left),
    /// and a device name Windows keeps for itself given an underscore ("Con" gives "Con_"). An exported mod's or mod
    /// pack's directory is named so.
    /// </summary>
    public static string GetSafeName(string name)
    {
        string safeName = CreateSafeName(name);
        int dotIndex = safeName.IndexOf('.');
        int baseLength = dotIndex >= 0 ? dotIndex : safeName.Length;

        return ReservedNames.Contains(safeName[..baseLength].TrimEnd()) ? safeName.Insert(baseLength, ReplacementCharacter.ToString()) : safeName;
    }

    /// <summary>
    /// The path of a mod file inside its mod's directory, from the file's game path ("AssetBundles/live2d/x" gives
    /// "live2d/x").
    /// </summary>
    /// <exception cref="InvalidDataException">
    /// The path would leave the mod's directory, or would be inside its <see cref="EditDirectoryName"/> or
    /// <see cref="UnusedDirectoryName"/> directory.
    /// </exception>
    public static string GetRelativeFilePath(string targetPath)
    {
        string[] segments = targetPath.Replace('\\', '/').Split('/');

        // Every mod file is in the AssetBundles directory, so it is left out of the paths inside a mod's directory.
        if (segments.Length > 1 && string.Equals(segments[0], AzurLaneFileConstants.AssetBundlesDirectory, StringComparison.OrdinalIgnoreCase))
            segments = segments[1..];

        if (!AreValidSegments(segments))
            throw new InvalidDataException($"'{targetPath}' is not a valid path for a mod file.");

        string firstSegment = segments[0];
        if (string.Equals(firstSegment, EditDirectoryName, StringComparison.OrdinalIgnoreCase))
            throw new InvalidDataException($"'{targetPath}' is inside the directory the Api keeps edits in.");

        if (string.Equals(firstSegment, UnusedDirectoryName, StringComparison.OrdinalIgnoreCase))
            throw new InvalidDataException($"'{targetPath}' is inside the directory of the mod's unused files.");

        return string.Join('/', segments);
    }

    /// <summary>
    /// An unused file's path (see <see cref="ModUnusedFile.Path"/>) with / between its directories ("notes\readme.txt"
    /// gives "notes/readme.txt").
    /// </summary>
    /// <exception cref="InvalidDataException">The path is empty, or would leave the directory it is in.</exception>
    public static string NormalizeUnusedFilePath(string path)
    {
        string[] segments = path.Replace('\\', '/').Split('/');

        if (!AreValidSegments(segments))
            throw new InvalidDataException($"'{path}' is not a valid path for an unused file.");

        return string.Join('/', segments);
    }

    /// <summary>
    /// The path of an unused file inside its mod's directory: its own path inside the <see cref="UnusedDirectoryName"/>
    /// directory ("readme.txt" gives "unused/readme.txt").
    /// </summary>
    /// <exception cref="InvalidDataException">The path is empty, or would leave the directory it is in.</exception>
    public static string GetRelativeUnusedFilePath(string path) =>
        $"{UnusedDirectoryName}/{NormalizeUnusedFilePath(path)}";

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

    // A control character (a NUL from a JSON file, say) is no file name on any system.
    private static bool AreValidSegments(string[] segments) =>
        !segments.Any(segment => segment is "" or "." or ".." || segment.Contains(':') || segment.Any(char.IsControl));

    private static string CreateSafeName(string name)
    {
        IEnumerable<char> query =
            from character in name
            select char.IsControl(character) || ForbiddenCharacters.Contains(character) ? ReplacementCharacter : character;

        string safeName = new string(query.ToArray());
        safeName = safeName.Length > MaximumNameLength ? safeName[..MaximumNameLength] : safeName;
        safeName = safeName.TrimEnd('.', ' ').TrimStart();

        return safeName.Length == 0 ? FallbackName : safeName;
    }
}
