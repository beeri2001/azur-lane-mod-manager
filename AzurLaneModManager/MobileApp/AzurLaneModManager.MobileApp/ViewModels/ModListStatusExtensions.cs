using AzurLaneModManager.DisplayedTexts;
using AzurLaneModManager.Ui.Theme;

namespace AzurLaneModManager.MobileApp.ViewModels;

public static class ModListStatusExtensions
{
    private static readonly Dictionary<ModListStatus, string> LabelsByStatus = new Dictionary<ModListStatus, string>
    {
        [ModListStatus.NotInstalled] = DisplayableText.Mod.StatusNotInstalled,
        [ModListStatus.Installed] = DisplayableText.Mod.StatusInstalled,
        [ModListStatus.BrokenInstall] = DisplayableText.Mod.StatusBrokenInstall,
        [ModListStatus.NoLongerApplied] = DisplayableText.Mod.StatusNoLongerApplied,
        [ModListStatus.InstalledOutdated] = DisplayableText.Mod.StatusInstalledOutdated,
        [ModListStatus.DeletedOnModServer] = DisplayableText.Mod.StatusDeletedOnModServer,
        [ModListStatus.NotFullySynced] = DisplayableText.Mod.StatusNotFullySynced,
        [ModListStatus.Installing] = DisplayableText.Mod.StatusInstalling,
        [ModListStatus.Uninstalling] = DisplayableText.Mod.StatusUninstalling,
        [ModListStatus.Unknown] = DisplayableText.Mod.StatusUnknown
    };

    private static readonly Dictionary<ModListStatus, Color> ColorsByStatus = new Dictionary<ModListStatus, Color>
    {
        [ModListStatus.NotInstalled] = AppColors.StatusNotInstalled,
        [ModListStatus.Installed] = AppColors.StatusInstalled,
        [ModListStatus.BrokenInstall] = AppColors.StatusProblem,
        [ModListStatus.NoLongerApplied] = AppColors.StatusWarning,
        // A newer version of the mod is news, not a problem: the earlier one still works.
        [ModListStatus.InstalledOutdated] = AppColors.StatusAvailable,
        [ModListStatus.DeletedOnModServer] = AppColors.StatusDeleted,
        [ModListStatus.NotFullySynced] = AppColors.StatusPending,
        [ModListStatus.Installing] = AppColors.StatusPending,
        [ModListStatus.Uninstalling] = AppColors.StatusPending,
        [ModListStatus.Unknown] = AppColors.StatusNotInstalled
    };

    /// <summary>
    /// What the cards and the state filter call the status, for example "Broken install".
    /// </summary>
    public static string ToLabel(this ModListStatus status) =>
        LabelsByStatus[status];

    /// <summary>
    /// The colour of the status, the same on the cards and in the state filter.
    /// </summary>
    public static Color ToColor(this ModListStatus status) =>
        ColorsByStatus[status];
}
