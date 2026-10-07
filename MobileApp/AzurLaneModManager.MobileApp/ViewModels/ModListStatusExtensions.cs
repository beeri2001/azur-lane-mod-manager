using System.Text;
using AzurLaneModManager.Ui.Theme;

namespace AzurLaneModManager.MobileApp.ViewModels;

public static class ModListStatusExtensions
{
    /// <summary>
    /// The status name as words: <see cref="ModListStatus.BrokenInstall"/> becomes "Broken install".
    /// </summary>
    public static string ToLabel(this ModListStatus status)
    {
        StringBuilder label = new();

        foreach (char letter in status.ToString())
        {
            if (char.IsUpper(letter) && label.Length > 0)
                label.Append(' ').Append(char.ToLowerInvariant(letter));
            else
                label.Append(letter);
        }

        return label.ToString();
    }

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
