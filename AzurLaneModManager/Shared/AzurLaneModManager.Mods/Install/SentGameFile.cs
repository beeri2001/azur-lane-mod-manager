namespace AzurLaneModManager.Mods.Install;

/// <summary>
/// A game file the phone sent to the mod server to import (a modded file no library mod had), as it was when it was sent.
/// This is entirely the phone's own, like <see cref="ModInstallState"/>: the scan for modded files leaves out a file it sent before, until it changes in the game.
/// </summary>
public class SentGameFile
{
    /// <summary>
    /// Path of the file in the game, relative to the game's files root, as <see cref="Files.ModFile.TargetPath"/>.
    /// </summary>
    public string TargetPath { get; set; } = string.Empty;

    public long ContentLength { get; set; }

    /// <summary>
    /// When the game's file was last written, as the game's file listing said when it was sent.
    /// </summary>
    public DateTime LastWriteTimeUtc { get; set; }

    /// <summary>
    /// SHA-256 of the content that was sent, lowercase hex.
    /// </summary>
    public string ContentHash { get; set; } = string.Empty;
}
