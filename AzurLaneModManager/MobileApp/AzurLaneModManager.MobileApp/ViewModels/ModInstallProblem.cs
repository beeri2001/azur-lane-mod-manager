using AzurLaneModManager.Mods;

namespace AzurLaneModManager.MobileApp.ViewModels;

/// <summary>
/// What stopped a mod from being installed or uninstalled, as the mod's details show it: the text, and the installed mods that are in the way when that is the
///  reason (the details then offer to replace them).
/// </summary>
public sealed class ModInstallProblem
{
    public string Text { get; }

    /// <summary>
    /// The installed mods that replace the same game files; empty when the problem is something else.
    /// </summary>
    public IReadOnlyList<Mod> Conflicts { get; }

    public ModInstallProblem(string text, IReadOnlyList<Mod> conflicts)
    {
        Text = text;
        Conflicts = conflicts;
    }
}
