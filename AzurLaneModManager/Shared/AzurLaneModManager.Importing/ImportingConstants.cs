namespace AzurLaneModManager.Importing;

/// <summary>
/// The names the importer recognizes in downloaded mods. The game's own names are in AzurLaneFiles and Core
/// (<see cref="AzurLaneFiles.AzurLaneFileConstants"/>, <see cref="Core.Mods.ModConstants"/>).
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
    /// What a mod's preview image is called (without the extension): "p", "preview", or a name ending in "-pic".
    /// </summary>
    internal static class PreviewNames
    {
        internal const string P = "p";
        internal const string Preview = "preview";
        internal const string PicSuffix = "-pic";
    }

    /// <summary>
    /// How the names of the bundles in the loading backgrounds directory start: login screens with "login" (login,
    /// login_260924), the rest are loading screens.
    /// </summary>
    internal static class LoadingBackgroundPrefixes
    {
        internal const string Login = "login";
    }
}
