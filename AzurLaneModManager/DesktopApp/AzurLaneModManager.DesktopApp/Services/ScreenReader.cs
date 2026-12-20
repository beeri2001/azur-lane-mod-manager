using System.Runtime.InteropServices;
using AzurLaneModManager.DesktopApp.Windowing;
using Microsoft.UI;
using Microsoft.UI.Windowing;

namespace AzurLaneModManager.DesktopApp.Services;

/// <summary>
/// Reads the PC's screens from Windows.
/// </summary>
public sealed partial class ScreenReader
{
    // The dots per inch at a scaling of 100%.
    private const double UnscaledDotsPerInch = 96;

    // MDT_EFFECTIVE_DPI: the dots per inch that Windows scales windows by.
    private const int EffectiveDotsPerInch = 0;

    /// <summary>
    /// The screens there are now, the main screen first.
    /// </summary>
    /// <exception cref="COMException">Windows did not give a screen's scaling.</exception>
    public IReadOnlyList<Screen> ReadAll()
    {
        // Read by position: looping over the list with foreach throws an InvalidCastException.
        IReadOnlyList<DisplayArea> foundAreas = DisplayArea.FindAll();
        List<DisplayArea> displayAreas = new List<DisplayArea>();
        for (int index = 0; index < foundAreas.Count; index++)
            displayAreas.Add(foundAreas[index]);

        IEnumerable<Screen> screens =
            from displayArea in displayAreas
            orderby displayArea.IsPrimary descending
            select Read(displayArea);

        return screens.ToList();
    }

    /// <summary>
    /// The screen that shows most of <paramref name="window"/>.
    /// </summary>
    /// <exception cref="COMException">Windows did not give the screen's scaling.</exception>
    public Screen ReadScreenOf(AppWindow window) =>
        Read(DisplayArea.GetFromWindowId(window.Id, DisplayAreaFallback.Nearest));

    private static Screen Read(DisplayArea displayArea)
    {
        IntPtr monitor = Win32Interop.GetMonitorFromDisplayId(displayArea.DisplayId);
        Marshal.ThrowExceptionForHR(GetDpiForMonitor(monitor, EffectiveDotsPerInch, out uint dotsPerInch, out _));

        ScreenRectangle workArea = new ScreenRectangle(displayArea.WorkArea.X, displayArea.WorkArea.Y, displayArea.WorkArea.Width, displayArea.WorkArea.Height);

        return new Screen(workArea, dotsPerInch / UnscaledDotsPerInch);
    }

    [LibraryImport("shcore.dll")]
    private static partial int GetDpiForMonitor(IntPtr monitor, int dotsPerInchType, out uint horizontalDotsPerInch, out uint verticalDotsPerInch);
}
