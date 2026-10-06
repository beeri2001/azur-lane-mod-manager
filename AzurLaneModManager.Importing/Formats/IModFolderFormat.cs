using AzurLaneModManager.Importing.Models.Formats;

namespace AzurLaneModManager.Importing.Formats;

/// <summary>
/// One way mods are laid out in folders. There is no standard layout, so each layout that turns up gets its own
/// format, and the importer is told which one to use for a folder.
/// </summary>
public interface IModFolderFormat
{
    /// <summary>
    /// The short name used to pick this format, for example <c>typed-bundles</c>.
    /// </summary>
    string Name { get; }

    string Description { get; }

    /// <summary>
    /// Find the mods under <paramref name="rootFolder"/>. Only reads folder and file names and sizes, never file
    /// contents. Formats are lenient about harmless things (loose notes, image files, odd casing) but a folder that is
    /// wrong, such as a misspelled game folder, comes back as an invalid result instead of being imported or dropped.
    /// </summary>
    IEnumerable<DiscoveryResult> Discover(string rootFolder);
}
