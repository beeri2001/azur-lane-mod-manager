using AzurLaneModManager.Settings;

namespace AzurLaneModManager.Ui.Services;

/// <summary>
/// Keeps the settings in the device's preferences (on Android the app's private preferences file).
/// The only class that touches the preferences.
/// </summary>
public sealed class PreferencesSettingsStore : ISettingsStore
{
    // The names the values are stored under.
    // Changing one loses what users saved under the old name.
    private static readonly Dictionary<Setting, string> KeysBySetting = new Dictionary<Setting, string>
    {
        [Setting.Theme] = "AppTheme",
        [Setting.ModCardSize] = "ModCardSize",
        [Setting.WindowPlacement] = "WindowPlacement",
        [Setting.ApiAddress] = "ApiAddress",
        [Setting.DiskAlmostFullGigabytes] = "DiskAlmostFullGigabytes",
        [Setting.ExportDirectory] = "ExportDirectory",
        [Setting.UpdatingToCommit] = "UpdatingToCommit",
        [Setting.GameFilesScanned] = "GameFilesScanned",
        [Setting.LastSyncTime] = "LastSyncTime"
    };

    public string? Read(Setting setting) =>
        Preferences.Default.Get<string?>(KeysBySetting[setting], null);

    public void Write(Setting setting, string value) =>
        Preferences.Default.Set(KeysBySetting[setting], value);

    public void Remove(Setting setting) =>
        Preferences.Default.Remove(KeysBySetting[setting]);
}
