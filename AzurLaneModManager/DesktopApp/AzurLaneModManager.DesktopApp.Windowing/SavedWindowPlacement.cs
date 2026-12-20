using System.Globalization;
using AzurLaneModManager.Settings;

namespace AzurLaneModManager.DesktopApp.Windowing;

/// <summary>
/// The placement the app's window had last time, kept in the settings as "x,y,width,height,scaling,maximised".
/// </summary>
public sealed class SavedWindowPlacement
{
    private const char Separator = ',';

    private readonly ISettingsStore _settingsStore;

    public SavedWindowPlacement(ISettingsStore settingsStore)
    {
        _settingsStore = settingsStore;
    }

    /// <summary>
    /// The saved placement; null when there is none, or when the saved value is no placement.
    /// </summary>
    public WindowPlacement? Read()
    {
        if (_settingsStore.Read(Setting.WindowPlacement)?.Split(Separator) is not [string x, string y, string width, string height, string scaling, string maximised])
            return null;

        if (!TryParse(x, out int parsedX) || !TryParse(y, out int parsedY) || !TryParse(width, out int parsedWidth) || !TryParse(height, out int parsedHeight))
            return null;

        if (!double.TryParse(scaling, NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture, out double parsedScaling) || !bool.TryParse(maximised, out bool isMaximised))
            return null;

        if (parsedWidth <= 0 || parsedHeight <= 0 || parsedScaling <= 0 || !double.IsFinite(parsedScaling))
            return null;

        return new WindowPlacement(new ScreenRectangle(parsedX, parsedY, parsedWidth, parsedHeight), parsedScaling, isMaximised);

        static bool TryParse(string text, out int number) =>
            int.TryParse(text, NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture, out number);
    }

    /// <summary>
    /// Save <paramref name="placement"/> for the next start.
    /// </summary>
    public void Save(WindowPlacement placement)
    {
        ScreenRectangle bounds = placement.Bounds;
        string value = string.Create(
            CultureInfo.InvariantCulture,
            $"{bounds.X},{bounds.Y},{bounds.Width},{bounds.Height},{placement.Scaling},{placement.IsMaximised}");

        _settingsStore.Write(Setting.WindowPlacement, value);
    }
}
