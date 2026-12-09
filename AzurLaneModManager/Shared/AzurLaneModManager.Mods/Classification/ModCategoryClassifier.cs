using AzurLaneModManager.AzurLaneFiles;

namespace AzurLaneModManager.Mods.Classification;

/// <summary>
/// The type of mod a game file belongs to, judged by the game directory it goes to and its name, the same for the importer and for every screen where a mod's files
///  change: a mod only holds files of its own type.
/// </summary>
public sealed class ModCategoryClassifier
{
    // The directories named by a skin's painting key.
    private static readonly HashSet<string> SkinDirectories = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
    {
        AzurLaneFileConstants.BundleDirectories.Painting,
        AzurLaneFileConstants.BundleDirectories.Paintings,
        AzurLaneFileConstants.BundleDirectories.PaintingFace,
        AzurLaneFileConstants.BundleDirectories.Live2D,
        AzurLaneFileConstants.BundleDirectories.SpinePainting,
        AzurLaneFileConstants.BundleDirectories.Char,
        AzurLaneFileConstants.BundleDirectories.ShipModels,
        AzurLaneFileConstants.BundleDirectories.ShipyardIcon,
        AzurLaneFileConstants.BundleDirectories.HeroHorizontalIcon,
        AzurLaneFileConstants.BundleDirectories.SquareIcon,
        AzurLaneFileConstants.BundleDirectories.QIcon,
        AzurLaneFileConstants.BundleDirectories.StoryIcon
    };

    // The category of the files of a mod whose files are classified as another category's.
    private static readonly IReadOnlyDictionary<string, string> FileCategories = new Dictionary<string, string>
    {
        [ModConstants.Categories.CharacterPainting] = ModConstants.Categories.Skin
    };

    /// <summary>
    /// The category (<see cref="ModConstants.Categories"/>) of a mod with the file <paramref name="fileName"/> in the game directory <paramref name="gameDirectory"/>:
    ///  a skin in a skin's directories, a login screen in the loading backgrounds directory when its name starts with "login", else a loading screen there.
    /// The gallery's copy of a loading screen, and its thumbnail, is a loading screen too (bg_17, bg_17_t): the game shows it with its custom loading screen setting on.
    /// Any file in the faction loading screens' directory is a faction loading screen.
    /// Null for a file of a type the suite does not support yet, the gallery's other pictures among them.
    /// </summary>
    public string? Classify(string gameDirectory, string fileName)
    {
        if (SkinDirectories.Contains(gameDirectory))
            return ModConstants.Categories.Skin;

        if (gameDirectory.Equals(AzurLaneFileConstants.BundleDirectories.FactionLoadingScreens, StringComparison.OrdinalIgnoreCase))
            return ModConstants.Categories.FactionLoadingScreen;

        if (gameDirectory.Equals(AzurLaneFileConstants.BundleDirectories.Gallery, StringComparison.OrdinalIgnoreCase))
            return fileName.StartsWith(AzurLaneFileConstants.GalleryPrefixes.LoadingScreen, StringComparison.OrdinalIgnoreCase) ? ModConstants.Categories.LoadingScreen : null;

        if (!gameDirectory.Equals(AzurLaneFileConstants.BundleDirectories.LoadingBackgrounds, StringComparison.OrdinalIgnoreCase))
            return null;

        return fileName.StartsWith(AzurLaneFileConstants.LoadingBackgroundPrefixes.Login, StringComparison.OrdinalIgnoreCase)
            ? ModConstants.Categories.LoginScreen
            : ModConstants.Categories.LoadingScreen;
    }

    /// <summary>
    /// Whether a mod of <paramref name="category"/> holds a file of <paramref name="fileCategory"/>, as <see cref="Classify"/> says: one of its own category, and a
    ///  character painting a skin's, whose files go where a skin's go.
    /// </summary>
    public bool CanHold(string category, string fileCategory) =>
        FileCategories.GetValueOrDefault(category, category) == fileCategory;
}
