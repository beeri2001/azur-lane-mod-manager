using AzurLaneModManager.Core.AzurLaneFiles;
using AzurLaneModManager.MobileApp.Services;

namespace AzurLaneModManager.MobileApp.Exceptions;

/// <summary>
/// Thrown wherever Azur Lane is expected to be closed (<see cref="IAzurLaneGameProcessChecker.IsGameRunningAsync"/>
/// via <see cref="ModInstaller"/>) but is running.
/// </summary>
public sealed class RequiresAzurLaneClosedException : Exception
{
    public RequiresAzurLaneClosedException() : base("Close Azur Lane before installing or uninstalling mods.")
    {
    }
}
