using AzurLaneModManager.MobileApp.Services;

namespace AzurLaneModManager.MobileApp.Exceptions;

/// <summary>
/// Thrown wherever Azur Lane is expected to be installed (<see cref="IGameLauncher.IsInstalled"/>) but is not.
/// </summary>
public sealed class RequiresAzurLaneInstalledException : Exception
{
    public RequiresAzurLaneInstalledException() : base("Azur Lane is not installed.")
    {
    }
}
