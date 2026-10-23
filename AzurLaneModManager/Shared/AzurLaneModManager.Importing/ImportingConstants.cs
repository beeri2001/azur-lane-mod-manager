namespace AzurLaneModManager.Importing;

/// <summary>
/// The names the importer recognizes in downloaded mods. The game's own names are in AzurLaneFiles and Mods
/// (<see cref="AzurLaneFiles.AzurLaneFileConstants"/>, <see cref="Mods.ModConstants"/>).
/// </summary>
internal static class ImportingConstants
{
    /// <summary>
    /// The file extensions that say what a file that is not a bundle is.
    /// </summary>
    internal static class FileExtensions
    {
        internal const string Png = ".png";
        internal const string Jpg = ".jpg";
        internal const string Jpeg = ".jpeg";
        internal const string Webp = ".webp";

        internal const string Text = ".txt";
        internal const string Ini = ".ini";
        internal const string Markdown = ".md";

        internal const string Rar = ".rar";
        internal const string SevenZip = ".7z";
        internal const string Zip = ".zip";
    }

    /// <summary>
    /// How the names of the bundles in the loading backgrounds directory start: login screens with "login" (login,
    /// login_260924), the rest are loading screens.
    /// </summary>
    internal static class LoadingBackgroundPrefixes
    {
        internal const string Login = "login";
    }

    /// <summary>
    /// How the bundles in the paintings directory end that hold a painting's pictures (its layers: "duyisibao_rw_tex");
    /// the painting itself ("duyisibao") lays them out.
    /// </summary>
    internal static class PaintingBundleSuffixes
    {
        internal const string Layer = "_tex";
    }
}
