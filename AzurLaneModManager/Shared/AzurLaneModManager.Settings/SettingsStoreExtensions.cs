namespace AzurLaneModManager.Settings;

/// <summary>
/// Reading and writing settings whose value is one of an enum's members.
/// </summary>
public static class SettingsStoreExtensions
{
    /// <summary>
    /// The saved choice for <paramref name="setting"/>, or <paramref name="fallback"/> when nothing is saved or what is
    /// saved is not one of the enum's members.
    /// </summary>
    public static TChoice ReadChoice<TChoice>(this ISettingsStore settingsStore, Setting setting, TChoice fallback) where TChoice : struct, Enum
    {
        string? saved = settingsStore.Read(setting);

        // Enum.TryParse also accepts a number that is no member, so the member is checked as well.
        if (Enum.TryParse(saved, out TChoice choice) && Enum.IsDefined(choice))
            return choice;

        return fallback;
    }

    /// <summary>
    /// Save <paramref name="choice"/> for <paramref name="setting"/>, by its name.
    /// </summary>
    public static void WriteChoice<TChoice>(this ISettingsStore settingsStore, Setting setting, TChoice choice) where TChoice : struct, Enum =>
        settingsStore.Write(setting, choice.ToString());
}
