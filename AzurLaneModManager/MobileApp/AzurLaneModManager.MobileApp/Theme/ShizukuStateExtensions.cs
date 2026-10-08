using AzurLaneModManager.MobileApp.ShizukuAccess.Connection;
using AzurLaneModManager.Ui.Theme;

namespace AzurLaneModManager.MobileApp.Theme;

public static class ShizukuStateExtensions
{
    /// <summary>
    /// The colour of the state: green when ready, amber when the user has something to do, red when Shizuku is not there.
    /// </summary>
    public static Color ToColor(this ShizukuState state) =>
        state switch
        {
            ShizukuState.Ready => AppColors.ShizukuReady,
            ShizukuState.PermissionRequired => AppColors.ShizukuNeedsAttention,
            ShizukuState.PermissionDenied => AppColors.ShizukuNeedsAttention,
            _ => AppColors.ShizukuUnavailable
        };
}
