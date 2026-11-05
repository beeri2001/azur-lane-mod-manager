using AzurLaneModManager.Mods.Classification;

namespace AzurLaneModManager.Mods;

/// <summary>
/// The known text values of a mod's metadata (see <see cref="ModMetadata"/>): stored in the catalog, sent by the Api and
/// shown in the apps' filters.
/// </summary>
public static class ModConstants
{
    /// <summary>
    /// The categories animated as <see cref="SkinSubCategories"/> says: a skin, and a story painting.
    /// </summary>
    public static readonly IReadOnlySet<string> AnimatedCategories = new HashSet<string>
    {
        Categories.Skin,
        Categories.StoryPainting
    };

    /// <summary>
    /// The values of <see cref="ModMetadata.Category"/>.
    /// </summary>
    public static class Categories
    {
        public const string Skin = "skin";

        public const string LoadingScreen = "loading-screen";

        public const string LoginScreen = "login-screen";

        /// <summary>
        /// A painting of a character of the story that is no ship; its files go where a skin's go.
        /// </summary>
        public const string StoryPainting = "story-painting";
    }

    /// <summary>
    /// The values of <see cref="ModMetadata.SubCategory"/> for a skin or a story painting: how it is animated (see
    /// <see cref="SkinSubType"/>).
    /// </summary>
    public static class SkinSubCategories
    {
        public const string Static = "static";

        public const string Dynamic = "dynamic";

        public const string Live2D = "live2d";
    }
}
