namespace AzurLaneModManager.Settings;

/// <summary>
/// The one place that reads and writes the apps' settings.
/// A value is kept as text; whoever owns a setting decides what the text means and what holds when nothing is saved.
/// </summary>
public interface ISettingsStore
{
    /// <summary>
    /// The saved value of <paramref name="setting"/>, or null when nothing is saved for it.
    /// </summary>
    string? Read(Setting setting);

    /// <summary>
    /// Save <paramref name="value"/> for <paramref name="setting"/>, replacing what was saved.
    /// </summary>
    void Write(Setting setting, string value);

    /// <summary>
    /// Forget what was saved for <paramref name="setting"/>, so that what holds when nothing is saved holds again.
    /// </summary>
    void Remove(Setting setting);
}
