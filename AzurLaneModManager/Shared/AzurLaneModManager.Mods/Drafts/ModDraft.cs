using AzurLaneModManager.Mods.Previews;

namespace AzurLaneModManager.Mods.Drafts;

/// <summary>
/// A mod that a client has started to upload and not committed yet: the metadata it announced, the files to expect, and
/// what has arrived. It is kept in the catalog database (its own table, apart from the mods), so it survives a restart of the
/// Api and a client that lost track of it can find it again. Committing turns it into a <see cref="Mod"/> with the same id.
/// </summary>
public class ModDraft : ModMetadata
{
    /// <summary>
    /// Whether a preview image will be uploaded too.
    /// </summary>
    public bool ExpectsPreview { get; set; }

    public bool PreviewReceived { get; set; }

    /// <summary>
    /// Whether a card image (see <see cref="Mod.HasCardImage"/>) will be uploaded too.
    /// </summary>
    public bool ExpectsCardImage { get; set; }

    public bool CardImageReceived { get; set; }

    /// <summary>
    /// How the mod's preview will be placed (see <see cref="Mod.PreviewPlacement"/>).
    /// </summary>
    public ModPreviewPlacement PreviewPlacement { get; set; } = new ModPreviewPlacement();

    /// <summary>
    /// When the draft last received something (UTC).
    /// </summary>
    public DateTime LastActivityUtc { get; set; }

    /// <summary>
    /// The files the draft announced, each with what the Api stored once it has arrived.
    /// </summary>
    public List<ModDraftFile> Files { get; set; } = [];

    /// <summary>
    /// The unused files (see <see cref="Mod.UnusedFiles"/>) the draft announced, each with what the Api stored once it
    /// has arrived.
    /// </summary>
    public List<ModDraftUnusedFile> UnusedFiles { get; set; } = [];
}
