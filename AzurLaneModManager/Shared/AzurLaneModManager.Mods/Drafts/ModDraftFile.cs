using AzurLaneModManager.Mods.Files;

namespace AzurLaneModManager.Mods.Drafts;

/// <summary>
/// One of the files a draft announced.
/// Until the file has arrived it has no hash and no length; then the client can compare the hash the Api computed with the one it computed itself.
/// </summary>
public class ModDraftFile
{
    public Guid Id { get; set; }

    /// <summary>
    /// The draft this file belongs to (the id its mod will get).
    /// </summary>
    public Guid ModId { get; set; }

    /// <summary>
    /// Path of the file in the game, see <see cref="ModFile.TargetPath"/>.
    /// </summary>
    public string TargetPath { get; set; } = string.Empty;

    /// <summary>
    /// SHA-256 of what the Api received, lowercase hex; null until the file has arrived.
    /// </summary>
    public string? ContentHash { get; set; }

    public long? ContentLength { get; set; }

    public bool IsReceived => ContentHash is not null;
}
