using AzurLaneModManager.Mods.Directories;
using AzurLaneModManager.Mods.Files;

namespace AzurLaneModManager.Mods.MetadataFiles;

/// <summary>
/// One unused file in a <see cref="ModMetadataFile"/> (see <see cref="ModUnusedFile"/>): its path with the mod, and what it holds.
/// </summary>
public sealed class ModMetadataFileUnusedEntry
{
    /// <summary>
    /// The path with the mod (see <see cref="ModUnusedFile.Path"/>); the file lies at that path inside the mod's unused directory
    ///  (<see cref="ModDirectoryLayout.GetRelativeUnusedFilePath"/>).
    /// </summary>
    public string Path { get; set; } = string.Empty;

    /// <summary>
    /// SHA-256 of the file, as lowercase hex.
    /// </summary>
    public string ContentHash { get; set; } = string.Empty;

    public long ContentLength { get; set; }
}
