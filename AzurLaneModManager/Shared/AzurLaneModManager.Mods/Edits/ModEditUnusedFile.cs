using AzurLaneModManager.Mods.Files;

namespace AzurLaneModManager.Mods.Edits;

/// <summary>
/// An unused file that arrived for an edit of a mod, with the hash and length the Api computed, so the client can compare them with its own.
/// </summary>
public class ModEditUnusedFile
{
    /// <summary>
    /// Path of the file inside the mod's directory, see <see cref="ModUnusedFile.Path"/>.
    /// </summary>
    public string Path { get; set; } = string.Empty;

    /// <summary>
    /// SHA-256 of what the Api received, lowercase hex.
    /// </summary>
    public string ContentHash { get; set; } = string.Empty;

    public long ContentLength { get; set; }
}
