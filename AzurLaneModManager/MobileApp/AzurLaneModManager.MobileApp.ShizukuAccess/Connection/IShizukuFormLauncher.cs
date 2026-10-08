namespace AzurLaneModManager.MobileApp.ShizukuAccess.Connection;

/// <summary>
/// Opens the app's Shizuku form. The single entry point for "Shizuku is not available", so any page can send the
/// user there without knowing what the form looks like.
/// </summary>
public interface IShizukuFormLauncher
{
    /// <summary>
    /// Open the Shizuku form. Does nothing when it is already open.
    /// </summary>
    Task ShowAsync();

    /// <summary>
    /// Open the Shizuku form, unless Shizuku is ready.
    /// </summary>
    Task ShowIfUnavailableAsync();
}
