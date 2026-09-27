using AzurLaneModManager.MobileApp.Exceptions;

namespace AzurLaneModManager.MobileApp.Services;

/// <summary>
/// Starts Azur Lane, so a mod can be applied and the game opened from one place.
/// </summary>
public interface IGameLauncher
{
    /// <summary>
    /// Whether the game is installed (and can be started) right now.
    /// </summary>
    bool IsInstalled { get; }

    /// <summary>
    /// Start the game.
    /// </summary>
    /// <exception cref="RequiresAzurLaneInstalledException">The game is not installed.</exception>
    void Launch();
}
