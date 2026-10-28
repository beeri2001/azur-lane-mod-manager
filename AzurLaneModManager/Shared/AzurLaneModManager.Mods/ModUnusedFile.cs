namespace AzurLaneModManager.Mods;

/// <summary>
/// A file that came with a mod but is never installed: a note, another image, an archive, or a bundle the mod cannot use
/// (damaged, or of a type no mod claims yet). It is kept so an export gives back everything the mod came with. The
/// file's bytes are never part of this model, they are fetched separately.
/// </summary>
public class ModUnusedFile
{
    public Guid Id { get; set; }

    public Guid ModId { get; set; }

    /// <summary>
    /// Path of the file inside the mod's directory as it came, with / between the directories, for example
    /// "notes/readme.txt".
    /// </summary>
    public string Path { get; set; } = string.Empty;

    /// <summary>
    /// SHA-256 of the file's content, lowercase hex.
    /// </summary>
    public string ContentHash { get; set; } = string.Empty;

    public long ContentLength { get; set; }
}
