namespace AzurLaneModManager.ApiContract.Updates;

/// <summary>
/// The kinds of file a release of the suite offers: what a file holds and the platform it runs on, named as .NET names runtimes.
/// Plain strings, not an enum, so a kind added in a later version does not break an older app.
/// Part of what stays the same in every version: only add to it, never rename or remove.
/// </summary>
public static class ReleaseFileKinds
{
    /// <summary>
    /// The zip with the desktop app, the tray program and the mod server for Windows.
    /// </summary>
    public const string DesktopAndApiWindowsX64 = "desktop-and-api-win-x64";

    /// <summary>
    /// The tar.gz with the mod server for Linux on 64-bit ARM, such as a Raspberry Pi.
    /// </summary>
    public const string ApiLinuxArm64 = "api-linux-arm64";

    /// <summary>
    /// The tar.gz with the mod server for Linux on a 64-bit PC or server.
    /// </summary>
    public const string ApiLinuxX64 = "api-linux-x64";

    /// <summary>
    /// The Android app's APK, for phones (arm64) and emulators (x64).
    /// </summary>
    public const string AndroidArm64AndX64 = "android-arm64-and-x64";
}
