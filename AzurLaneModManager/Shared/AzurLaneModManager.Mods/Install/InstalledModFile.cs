using AzurLaneModManager.Mods.Files;

namespace AzurLaneModManager.Mods.Install;

/// <summary>
/// One file the phone wrote into the game when it installed a mod, as it was then.
/// The mod's own files can change afterwards (an edit on the Api, brought over by a sync); these stay what is really in the game.
/// </summary>
public class InstalledModFile
{
    public Guid ModId { get; set; }

    /// <summary>
    /// Path of the file in the game, relative to the game's files root, as <see cref="ModFile.TargetPath"/>.
    /// </summary>
    public string TargetPath { get; set; } = string.Empty;

    /// <summary>
    /// SHA-256 of the content that was written, lowercase hex.
    /// </summary>
    public string ContentHash { get; set; } = string.Empty;

    public long ContentLength { get; set; }
}
