using AzurLaneModManager.Mods;

namespace AzurLaneModManager.MobileApp.ViewModels;

/// <summary>
/// What stopped a mod from being installed or uninstalled, as the mod's details show it: the text, and what is in the way when that is the reason (the installed mods
///  that replace the same game files, and the modded game files no library mod has); the details then offer to replace it.
/// </summary>
public sealed class ModInstallProblem
{
    public string Text { get; }

    /// <summary>
    /// The installed mods that replace the same game files; empty when the problem is something else.
    /// </summary>
    public IReadOnlyList<Mod> Conflicts { get; }

    /// <summary>
    /// The target paths of the modded game files no library mod has that the install would replace; empty when the problem is something else.
    /// </summary>
    public IReadOnlyList<string> UnknownModdedFiles { get; }

    /// <summary>
    /// Whether something is in the way that the user can choose to replace.
    /// </summary>
    public bool IsInTheWay => Conflicts.Count > 0 || UnknownModdedFiles.Count > 0;

    public ModInstallProblem(string text, IReadOnlyList<Mod> conflicts, IReadOnlyList<string> unknownModdedFiles)
    {
        Text = text;
        Conflicts = conflicts;
        UnknownModdedFiles = unknownModdedFiles;
    }
}
