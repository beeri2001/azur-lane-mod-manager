namespace AzurLaneModManager.Core.Mods;

/// <summary>
/// The known text values of a mod's metadata (see <see cref="ModMetadata"/>): stored in the catalog, sent by the Api and
/// shown in the apps' filters.
/// </summary>
public static class ModConstants
{
    /// <summary>
    /// The values of <see cref="ModMetadata.Category"/>.
    /// </summary>
    public static class Categories
    {
        public const string Skin = "skin";

        public const string LoadingScreen = "loading-screen";

        public const string LoginScreen = "login-screen";
    }

    /// <summary>
    /// The values of <see cref="ModMetadata.SubCategory"/> for a skin: how it is animated (see <see cref="SkinSubType"/>).
    /// The importer uses the animated ones as tags too.
    /// </summary>
    public static class SkinSubCategories
    {
        public const string Static = "static";

        public const string Dynamic = "dynamic";

        public const string Live2D = "live2d";
    }
}
