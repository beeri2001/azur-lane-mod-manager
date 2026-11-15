using AzurLaneModManager.Mods.Files;

namespace AzurLaneModManager.Mods.Drafts;

/// <summary>
/// One of the unused files (see <see cref="ModUnusedFile"/>) a draft announced.
/// Until the file has arrived it has no hash and no length.
/// </summary>
public class ModDraftUnusedFile
{
    public Guid Id { get; set; }

    /// <summary>
    /// The draft this file belongs to (the id its mod will get).
    /// </summary>
    public Guid ModId { get; set; }

    /// <summary>
    /// Path of the file inside the mod's directory, see <see cref="ModUnusedFile.Path"/>.
    /// </summary>
    public string Path { get; set; } = string.Empty;

    /// <summary>
    /// SHA-256 of what the Api received, lowercase hex; null until the file has arrived.
    /// </summary>
    public string? ContentHash { get; set; }

    public long? ContentLength { get; set; }

    public bool IsReceived => ContentHash is not null;
}
