namespace AzurLaneModManager.AzurLaneFiles;

/// <summary>
/// Recognizes the game's bundle directories (see <see cref="AzurLaneFileConstants.BundleDirectories"/>) in directory
/// names; any other name (a typo, "texture2d", "live2d backup", ...) is not a game directory.
/// </summary>
public static class KnownGameDirectories
{
    private static readonly string[] OrderedNames =
    [
        AzurLaneFileConstants.BundleDirectories.Live2D,
        AzurLaneFileConstants.BundleDirectories.Painting,
        AzurLaneFileConstants.BundleDirectories.PaintingFace,
        AzurLaneFileConstants.BundleDirectories.Paintings,
        AzurLaneFileConstants.BundleDirectories.ShipyardIcon,
        AzurLaneFileConstants.BundleDirectories.SpinePainting,
        AzurLaneFileConstants.BundleDirectories.LoadingBackgrounds,
        AzurLaneFileConstants.BundleDirectories.HeroHorizontalIcon,
        AzurLaneFileConstants.BundleDirectories.SquareIcon,
        AzurLaneFileConstants.BundleDirectories.StoryIcon
    ];

    private static readonly HashSet<string> KnownNames = new HashSet<string>(OrderedNames, StringComparer.OrdinalIgnoreCase);

    /// <summary>
    /// Every known game directory, in lower case, for a choice of one (the import review's game directory of a loose
    /// bundle).
    /// </summary>
    public static IReadOnlyList<string> Names => OrderedNames;

    /// <summary>
    /// The game directory a directory with exactly this name is (letter case ignored), in lower case; null when it is
    /// none.
    /// </summary>
    public static string? FindExactMatch(string directoryName) =>
        KnownNames.Contains(directoryName) ? directoryName.ToLowerInvariant() : null;

    /// <summary>
    /// The game directory whose name the directory name starts with, followed by nothing or by a character that is no
    /// letter or digit ("spinepainting -New5" gives "spinepainting", "loadingbg (don't know)" gives "loadingbg"), in
    /// lower case; null when it starts with none.
    /// </summary>
    public static string? FindGameDirectoryPrefix(string directoryName)
    {
        IEnumerable<string> query =
            from knownName in KnownNames
            where directoryName.StartsWith(knownName, StringComparison.OrdinalIgnoreCase)
            where directoryName.Length == knownName.Length || !char.IsLetterOrDigit(directoryName[knownName.Length])
            select knownName;

        return query.FirstOrDefault();
    }
}
