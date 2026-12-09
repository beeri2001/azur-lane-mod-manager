using AzurLaneModManager.Mods.Classification;

namespace AzurLaneModManager.Mods;

/// <summary>
/// The known text values of a mod's metadata (see <see cref="ModMetadata"/>): stored in the catalog, sent by the Api and shown in the apps' filters.
/// </summary>
public static class ModConstants
{
    /// <summary>
    /// The categories animated as <see cref="SkinSubCategories"/> says: a skin, and a character painting.
    /// </summary>
    public static readonly IReadOnlySet<string> AnimatedCategories = new HashSet<string>
    {
        Categories.Skin,
        Categories.CharacterPainting
    };

    /// <summary>
    /// The values of <see cref="ModDetails.Category"/>.
    /// </summary>
    public static class Categories
    {
        public const string Skin = "skin";

        public const string LoadingScreen = "loading-screen";

        public const string LoginScreen = "login-screen";

        /// <summary>
        /// A faction's loading screen, which the game shows while it starts: the faction's name, one of its ships and a background (newloading).
        /// </summary>
        public const string FactionLoadingScreen = "faction-loading-screen";

        /// <summary>
        /// A painting of a character of the game that is not a ship, such as TB, Navi or the Explorer; its files go where a skin's go.
        /// </summary>
        public const string CharacterPainting = "character-painting";
    }

    /// <summary>
    /// The values of <see cref="ModDetails.SubCategory"/> for a skin or a character painting: how it is animated (see <see cref="SkinSubType"/>).
    /// </summary>
    public static class SkinSubCategories
    {
        public const string Static = "static";

        public const string Dynamic = "dynamic";

        public const string Live2D = "live2d";
    }
}
