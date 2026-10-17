using AzurLaneModManager.DisplayedTexts;
using AzurLaneModManager.MobileApp.ShizukuAccess.Connection;
using AzurLaneModManager.Ui.Theme;

namespace AzurLaneModManager.MobileApp.Theme;

public static class ShizukuStateExtensions
{
    private static readonly Dictionary<ShizukuState, string> LabelsByState = new Dictionary<ShizukuState, string>
    {
        [ShizukuState.NotInstalled] = DisplayableText.Shizuku.StateNotInstalled,
        [ShizukuState.NotRunning] = DisplayableText.Shizuku.StateNotRunning,
        [ShizukuState.PermissionRequired] = DisplayableText.Shizuku.StatePermissionRequired,
        [ShizukuState.PermissionDenied] = DisplayableText.Shizuku.StatePermissionDenied,
        [ShizukuState.Ready] = DisplayableText.Shizuku.StateReady
    };

    // Green when ready, amber when the user has something to do, red when Shizuku is not there.
    private static readonly Dictionary<ShizukuState, Color> ColorsByState = new Dictionary<ShizukuState, Color>
    {
        [ShizukuState.NotInstalled] = AppColors.ShizukuUnavailable,
        [ShizukuState.NotRunning] = AppColors.ShizukuUnavailable,
        [ShizukuState.PermissionRequired] = AppColors.ShizukuNeedsAttention,
        [ShizukuState.PermissionDenied] = AppColors.ShizukuNeedsAttention,
        [ShizukuState.Ready] = AppColors.ShizukuReady
    };

    /// <summary>
    /// The state in a few words, for example "Not running", for where the title already says it is about Shizuku.
    /// </summary>
    public static string ToLabel(this ShizukuState state) =>
        LabelsByState[state];

    /// <summary>
    /// The colour of the state: green when ready, amber when the user has something to do, red when Shizuku is not there.
    /// </summary>
    public static Color ToColor(this ShizukuState state) =>
        ColorsByState[state];
}
