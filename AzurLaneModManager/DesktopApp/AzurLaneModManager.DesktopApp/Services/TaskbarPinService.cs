using System.Runtime.InteropServices;
using System.Runtime.InteropServices.Marshalling;
using AzurLaneModManager.DisplayedTexts;
using AzurLaneModManager.Mvvm;
using AzurLaneModManager.Releases;

namespace AzurLaneModManager.DesktopApp.Services;

/// <summary>
/// Makes a taskbar pin the user creates from the running app start the app's launcher, which first finishes an update that was cut off, instead of the app itself.
/// </summary>
public sealed partial class TaskbarPinService
{
    // System.AppUserModel.ID: Windows groups a window with the pin that has the same one, and only reads the relaunch values of a window that has one.
    // It is stored in the user's pins, so it never changes.
    private const string ApplicationId = "AzurLaneModManager.DesktopApp";

    private const ushort TextValueType = 31;

    // The System.AppUserModel properties a window can have (propkey.h).
    private static readonly Guid ApplicationProperties = new Guid("9F4C2855-9F79-4B39-A8D0-E1D42DE1D5F3");
    private static readonly PropertyKey RelaunchCommandKey = new PropertyKey(ApplicationProperties, 2);
    private static readonly PropertyKey RelaunchDisplayNameKey = new PropertyKey(ApplicationProperties, 4);
    private static readonly PropertyKey ApplicationIdKey = new PropertyKey(ApplicationProperties, 5);

    private readonly ReleaseDirectoryLocator _releaseDirectoryLocator = new ReleaseDirectoryLocator();
    private readonly IErrorReporter _errorReporter;

    public TaskbarPinService(IErrorReporter errorReporter)
    {
        _errorReporter = errorReporter;
    }

    /// <summary>
    /// Tell Windows before <paramref name="window"/> shows what a pin created from it starts.
    /// An app that does not run from a release has no launcher, and its window stays as it is.
    /// </summary>
    public void Attach(Window window)
    {
        string? releaseDirectory = _releaseDirectoryLocator.Find(AppContext.BaseDirectory, LaunchedProgram.DesktopApp);
        if (releaseDirectory is null)
            return;

        string launcherPath = Path.Combine(releaseDirectory, ReleaseLayout.LauncherFileNames[LaunchedProgram.DesktopApp]);
        window.Created += OnCreated;

        void OnCreated(object? sender, EventArgs eventArgs)
        {
            if (window.Handler?.PlatformView is not Microsoft.UI.Xaml.Window nativeWindow)
                return;

            // The app works without this too, only a pin then starts the app itself.
            try
            {
                IPropertyStore properties = OpenProperties(WinRT.Interop.WindowNative.GetWindowHandle(nativeWindow));
                SetPinTarget(properties, launcherPath);
                nativeWindow.Closed += (_, _) => RemovePinTarget(properties);
            }
            catch (Exception exception)
            {
                _errorReporter.Report(exception, "Telling Windows what a taskbar pin starts");
            }
        }
    }

    // The id goes last: Windows reads the others when it is set.
    private static void SetPinTarget(IPropertyStore properties, string launcherPath)
    {
        SetText(properties, RelaunchCommandKey, $"\"{launcherPath}\"");
        SetText(properties, RelaunchDisplayNameKey, DisplayableText.Common.AppName);
        SetText(properties, ApplicationIdKey, ApplicationId);
    }

    // Windows only gives back the memory of a window's properties when they are removed before the window is gone.
    private void RemovePinTarget(IPropertyStore properties)
    {
        try
        {
            foreach (PropertyKey key in (PropertyKey[])[ApplicationIdKey, RelaunchDisplayNameKey, RelaunchCommandKey])
                properties.SetValue(key, new PropertyValue());
        }
        catch (Exception exception)
        {
            _errorReporter.Report(exception, "Removing what a taskbar pin starts from the closing window");
        }
    }

    private static IPropertyStore OpenProperties(IntPtr windowHandle)
    {
        Marshal.ThrowExceptionForHR(SHGetPropertyStoreForWindow(windowHandle, typeof(IPropertyStore).GUID, out IPropertyStore properties));

        return properties;
    }

    private static void SetText(IPropertyStore properties, PropertyKey key, string text)
    {
        IntPtr textPointer = Marshal.StringToCoTaskMemUni(text);
        try
        {
            // The window gets a copy of the text.
            properties.SetValue(key, new PropertyValue(TextValueType, textPointer));
        }
        finally
        {
            Marshal.FreeCoTaskMem(textPointer);
        }
    }

    [LibraryImport("shell32.dll")]
    private static partial int SHGetPropertyStoreForWindow(IntPtr window, in Guid interfaceId, out IPropertyStore properties);

    /// <summary>
    /// Windows' IPropertyStore; the methods are in its order.
    /// </summary>
    [GeneratedComInterface]
    [Guid("886D8EEB-8CF2-4446-8D02-CDBA1DBDCF99")]
    internal partial interface IPropertyStore
    {
        uint GetCount();

        PropertyKey GetAt(uint index);

        PropertyValue GetValue(in PropertyKey key);

        void SetValue(in PropertyKey key, in PropertyValue value);

        void Commit();
    }

    /// <summary>
    /// Windows' PROPERTYKEY.
    /// </summary>
    [StructLayout(LayoutKind.Sequential)]
    internal readonly struct PropertyKey
    {
        private readonly Guid _group;
        private readonly uint _number;

        public PropertyKey(Guid group, uint number)
        {
            _group = group;
            _number = number;
        }
    }

    /// <summary>
    /// Windows' PROPVARIANT, for a text; without values it is VT_EMPTY, which removes a property.
    /// </summary>
    [StructLayout(LayoutKind.Sequential)]
    internal readonly struct PropertyValue
    {
        private readonly ushort _type;
        private readonly ushort _reserved1;
        private readonly ushort _reserved2;
        private readonly ushort _reserved3;
        private readonly IntPtr _value;
        // The largest values fill two pointers.
        private readonly IntPtr _secondValue;

        public PropertyValue(ushort type, IntPtr value)
        {
            _type = type;
            _value = value;
        }
    }
}
