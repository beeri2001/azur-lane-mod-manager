using Android;
using Android.Content.PM;

namespace AzurLaneModManager.MobileApp.ApiIntegration;

/// <summary>
/// Android's permission to reach devices on the local network, which Android 17 (API 37) introduced; older versions always allow it.
/// Without it, connections to the local network are blocked, and <see cref="Android.Net.Nsd.NsdManager"/> lets the user pick a device in a window of Android at every search.
/// </summary>
public sealed class LocalNetworkPermission
{
    /// <summary>
    /// The permissions to ask the user for: none on a version of Android that does not have this one.
    /// </summary>
    public string[] RequiredPermissions =>
        OperatingSystem.IsAndroidVersionAtLeast(37) ? [Manifest.Permission.AccessLocalNetwork] : [];

    /// <summary>
    /// Whether the app may reach the local network now; the user can change this in Android's settings at any time.
    /// </summary>
    public bool IsGranted =>
        Array.TrueForAll(RequiredPermissions, permission => Android.App.Application.Context.CheckSelfPermission(permission) == Permission.Granted);
}
