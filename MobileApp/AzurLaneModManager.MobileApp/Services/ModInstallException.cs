namespace AzurLaneModManager.MobileApp.Services;

/// <summary>
/// An install or uninstall that could not be done, with a message that can be shown to the user as it is.
/// </summary>
public sealed class ModInstallException : Exception
{
    public ModInstallException(string message) : base(message)
    {
    }

    public ModInstallException(string message, Exception innerException) : base(message, innerException)
    {
    }
}
