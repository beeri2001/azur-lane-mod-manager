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
        [ModListStatus.NotFullySynced] = DisplayableText.Mod.StatusNotFullySynced,
        [ModListStatus.Installing] = DisplayableText.Mod.StatusInstalling,
        [ModListStatus.Uninstalling] = DisplayableText.Mod.StatusUninstalling,
        [ModListStatus.Unknown] = DisplayableText.Mod.StatusUnknown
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
        status switch
        {
            ModListStatus.Installed => AppColors.StatusInstalled,
            ModListStatus.NotFullySynced or ModListStatus.Installing or ModListStatus.Uninstalling => AppColors.StatusPending,
            ModListStatus.NoLongerApplied => AppColors.StatusWarning,
            ModListStatus.BrokenInstall => AppColors.StatusProblem,
            _ => AppColors.StatusNotInstalled
        };
}
