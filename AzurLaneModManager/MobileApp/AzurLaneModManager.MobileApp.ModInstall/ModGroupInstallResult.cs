using AzurLaneModManager.Mods;

namespace AzurLaneModManager.MobileApp.ModInstall;

/// <summary>
/// What became of each mod when a group was installed or uninstalled (<see cref="ModGroupInstaller"/>).
/// A mod that needed nothing is in none of the lists.
/// </summary>
public sealed class ModGroupInstallResult
{
    /// <summary>
    /// The mods that were installed or uninstalled.
    /// </summary>
    public IReadOnlyList<Mod> ChangedMods { get; }

    /// <summary>
    /// The mods left out because they would overwrite a modded game file no library mod has.
    /// </summary>
    public IReadOnlyList<Mod> SkippedMods { get; }

    /// <summary>
    /// The mods left out because not all of their files are on the phone.
    /// </summary>
    public IReadOnlyList<Mod> NotFullySyncedMods { get; }

    /// <summary>
    /// The mods that could not be installed or uninstalled for another reason.
    /// </summary>
    public IReadOnlyList<Mod> FailedMods { get; }

    public ModGroupInstallResult(
        IReadOnlyList<Mod> changedMods, IReadOnlyList<Mod> skippedMods, IReadOnlyList<Mod> notFullySyncedMods, IReadOnlyList<Mod> failedMods)
    {
        ChangedMods = changedMods;
        SkippedMods = skippedMods;
        NotFullySyncedMods = notFullySyncedMods;
        FailedMods = failedMods;
    }
}
