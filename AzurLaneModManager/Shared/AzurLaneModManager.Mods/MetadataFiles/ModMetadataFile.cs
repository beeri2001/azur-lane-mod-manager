using System.Text.Encodings.Web;
using System.Text.Json;
using AzurLaneModManager.Mods.Previews;

namespace AzurLaneModManager.Mods.MetadataFiles;

/// <summary>
/// The suite's own description of a mod on disk, <see cref="FileName"/> in the mod's directory, which holds the mod as
/// <see cref="ModDirectoryLayout"/> lays it out: the game files at their game paths, the unused files in their own
/// directory, and the preview. The desktop app's
/// export writes it (<see cref="ModMetadataFileWriter"/>), and the import recognizes a mod by it and takes everything
/// from it (<see cref="ModMetadataFileReader"/>), so an exported mod comes back as it was: its details, its files and
/// how its preview is placed. Not kept: the card image (created again from the preview at the placement's crop), and the
/// mod server's id and revision, which belong to one mod server.
/// </summary>
public sealed class ModMetadataFile
{
    /// <summary>
    /// The file's name in the mod's directory.
    /// </summary>
    public const string FileName = "mod-metadata.almm.json";

    /// <summary>
    /// The version this build writes, and the only one it reads. Raised when the fields change in a way an older
    /// reader would get wrong.
    /// </summary>
    public const int CurrentFormatVersion = 1;

    public int FormatVersion { get; set; } = CurrentFormatVersion;

    public string Name { get; set; } = string.Empty;

    public string Description { get; set; } = string.Empty;

    public List<string> Authors { get; set; } = [];

    public string? Source { get; set; }

    public string Category { get; set; } = string.Empty;

    public string? SubCategory { get; set; }

    /// <summary>
    /// See <see cref="ModMetadata.ShipIds"/>.
    /// </summary>
    public List<int> ShipIds { get; set; } = [];

    public List<string> Tags { get; set; } = [];

    /// <summary>
    /// The game files, each at its place in the directory (<see cref="ModDirectoryLayout.GetRelativeFilePath"/>).
    /// </summary>
    public List<ModMetadataFileEntry> Files { get; set; } = [];

    /// <summary>
    /// The unused files, each in the unused directory at its path
    /// (<see cref="ModDirectoryLayout.GetRelativeUnusedFilePath"/>). A file without the list, as written before there were
    /// unused files, has none.
    /// </summary>
    public List<ModMetadataFileUnusedEntry> UnusedFiles { get; set; } = [];

    /// <summary>
    /// The preview image's file name in the directory (for example "preview.png"), or null when the mod has none.
    /// </summary>
    public string? Preview { get; set; }

    public ModPreviewPlacement PreviewPlacement { get; set; } = new ModPreviewPlacement();

    // The web's camelCase names, exactly (the version is read by its name first), laid out for a person to read, with
    // names in any script written as they are: the file goes along with the mod, and may be looked at. It is a file,
    // never put into a web page, so the relaxed escaping is safe.
    internal static readonly JsonSerializerOptions JsonOptions = new JsonSerializerOptions(JsonSerializerDefaults.Web)
    {
        WriteIndented = true,
        PropertyNameCaseInsensitive = false,
        Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping
    };

    /// <summary>
    /// Creates metadata files.
    /// </summary>
    public static class Factory
    {
        /// <summary>
        /// The metadata file of <paramref name="mod"/>, whose preview is <paramref name="previewFileName"/> in its
        /// directory (null without one).
        /// </summary>
        public static ModMetadataFile ForMod(Mod mod, string? previewFileName)
        {
            IEnumerable<ModMetadataFileEntry> query =
                from file in mod.Files
                orderby file.TargetPath
                select new ModMetadataFileEntry { TargetPath = file.TargetPath, ContentHash = file.ContentHash, ContentLength = file.ContentLength };

            IEnumerable<ModMetadataFileUnusedEntry> unusedQuery =
                from file in mod.UnusedFiles
                orderby file.Path
                select new ModMetadataFileUnusedEntry { Path = file.Path, ContentHash = file.ContentHash, ContentLength = file.ContentLength };

            List<ModMetadataFileEntry> files = query.ToList();
            List<ModMetadataFileUnusedEntry> unusedFiles = unusedQuery.ToList();

            return new ModMetadataFile
            {
                Name = mod.Name,
                Description = mod.Description,
                Authors = mod.Authors.ToList(),
                Source = mod.Source,
                Category = mod.Category,
                SubCategory = mod.SubCategory,
                ShipIds = mod.ShipIds.ToList(),
                Tags = mod.Tags.ToList(),
                Files = files,
                UnusedFiles = unusedFiles,
                Preview = previewFileName,
                PreviewPlacement = mod.PreviewPlacement.Copy()
            };
        }
    }
}
