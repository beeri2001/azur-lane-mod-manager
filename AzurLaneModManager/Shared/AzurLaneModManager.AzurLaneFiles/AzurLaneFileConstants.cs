namespace AzurLaneModManager.AzurLaneFiles;

/// <summary>
/// The names in the game's own file layout that the apps and the importer share.
/// Where those directories are on the phone is in <see cref="AzurLaneGamePaths"/>.
/// </summary>
public static class AzurLaneFileConstants
{
    /// <summary>
    /// The game directory that holds every bundle a mod can replace.
    /// </summary>
    public const string AssetBundlesDirectory = "AssetBundles";

    /// <summary>
    /// The directories in <see cref="AssetBundlesDirectory"/> that mods put bundles in.
    /// Taken from the game's own AssetBundles directory (2026-09-25); add a name here once it is confirmed to exist in the game.
    /// </summary>
    public static class BundleDirectories
    {
        /// <summary>
        /// Live2D models.
        /// </summary>
        public const string Live2D = "live2d";

        /// <summary>
        /// Static paintings.
        /// </summary>
        public const string Painting = "painting";

        /// <summary>
        /// The faces (expressions) drawn over a painting.
        /// </summary>
        public const string PaintingFace = "paintingface";

        public const string Paintings = "paintings";

        /// <summary>
        /// The ship's icon in the shipyard.
        /// </summary>
        public const string ShipyardIcon = "shipyardicon";

        /// <summary>
        /// Animated (Spine) paintings.
        /// </summary>
        public const string SpinePainting = "spinepainting";

        /// <summary>
        /// Loading and login screen backgrounds.
        /// </summary>
        public const string LoadingBackgrounds = "loadingbg";

        /// <summary>
        /// The faction loading screens (loading_01 to loading_10), one per faction, which the game shows while it starts: the faction's name, one of its ships and a
        ///  background.
        /// The game keeps them in its OBB; a mod's copy goes in this directory among the downloaded bundles.
        /// </summary>
        public const string FactionLoadingScreens = "newloading";

        /// <summary>
        /// The gallery's pictures, each with a thumbnail of its own (see <see cref="GalleryPrefixes"/> and <see cref="GallerySuffixes"/>).
        /// </summary>
        public const string Gallery = "gallerypic";

        /// <summary>
        /// The ship's wide (horizontal) icon.
        /// </summary>
        public const string HeroHorizontalIcon = "herohrzicon";

        public const string SquareIcon = "squareicon";

        public const string StoryIcon = "storyicon";

        public const string Char = "char";

        public const string ShipModels = "shipmodels";

        public const string QIcon = "qicon";
    }

    /// <summary>
    /// How the names of the bundles in <see cref="BundleDirectories.LoadingBackgrounds"/> start: login screens with "login" (login, login_260924), the rest are loading
    ///  screens (bg_10, bg_build_1).
    /// </summary>
    public static class LoadingBackgroundPrefixes
    {
        public const string Login = "login";
    }

    /// <summary>
    /// How the names of the bundles in <see cref="BundleDirectories.Gallery"/> start: its copies of the loading screens with "bg_" (bg_17), which the game shows with
    ///  its custom loading screen setting on; its other pictures do not (gallerypic12).
    /// </summary>
    public static class GalleryPrefixes
    {
        public const string LoadingScreen = "bg_";
    }

    /// <summary>
    /// How the names of the bundles in <see cref="BundleDirectories.Gallery"/> end: a picture's thumbnail is its name with "_t" after it (bg_17_t).
    /// </summary>
    public static class GallerySuffixes
    {
        public const string Thumbnail = "_t";
    }
}
