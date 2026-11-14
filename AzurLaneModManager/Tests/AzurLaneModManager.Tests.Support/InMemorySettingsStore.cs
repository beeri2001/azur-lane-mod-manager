using AzurLaneModManager.Settings;

namespace AzurLaneModManager.Tests.Support;

/// <summary>
/// A settings store that keeps its values in memory, so a test never touches a device's preferences.
/// </summary>
public sealed class InMemorySettingsStore : ISettingsStore
{
    private readonly Dictionary<Setting, string> _valuesBySetting = new Dictionary<Setting, string>();

    public string? Read(Setting setting) =>
        _valuesBySetting.GetValueOrDefault(setting);

    public void Write(Setting setting, string value) =>
        _valuesBySetting[setting] = value;

    public void Remove(Setting setting) =>
        _valuesBySetting.Remove(setting);
}
