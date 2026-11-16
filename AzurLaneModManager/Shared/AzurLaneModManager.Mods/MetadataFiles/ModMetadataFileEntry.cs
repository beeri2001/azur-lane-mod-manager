using AzurLaneModManager.Mods.Directories;
using AzurLaneModManager.Mods.Files;

namespace AzurLaneModManager.Mods.MetadataFiles;

/// <summary>
/// One game file in a <see cref="ModMetadataFile"/>: where it goes in the game, and what it holds, so the import can tell a file that was changed or cut short.
/// </summary>
public sealed class ModMetadataFileEntry
{
    /// <summary>
    /// The game path (see <see cref="ModFile.TargetPath"/>); the file lies at its place in the mod's directory (<see cref="ModDirectoryLayout.GetRelativeFilePath"/>).
    /// </summary>
    public string TargetPath { get; set; } = string.Empty;

    /// <summary>
    /// SHA-256 of the file, as lowercase hex.
    /// </summary>
    public string ContentHash { get; set; } = string.Empty;

    public long ContentLength { get; set; }
}
