using AzurLaneModManager.Core.AzurLaneFiles;
using AzurLaneModManager.Core.AzurLaneFiles.Exceptions;
using AzurLaneModManager.MobileApp.ShizukuAccess.Commands;
using AzurLaneModManager.MobileApp.ShizukuAccess.Connection;

namespace AzurLaneModManager.MobileApp.ShizukuAccess.Processes;

/// <summary>
/// Checks whether Azur Lane is running through Shizuku, using "pidof" run with Shizuku's privileges (an ordinary
/// app cannot see another app's running processes on modern Android).
/// </summary>
public sealed class AzurLaneGameProcessChecker_Shizuku : IAzurLaneGameProcessChecker
{
    private readonly ShizukuService _shizukuService;
    private readonly ShizukuCommandRunner _commandRunner = new();

    public AzurLaneGameProcessChecker_Shizuku(ShizukuService shizukuService)
    {
        _shizukuService = shizukuService;
    }

    public async Task<bool> IsGameRunningAsync(CancellationToken cancellationToken = default)
    {
        if (_shizukuService.State != ShizukuState.Ready)
            throw new AzurLaneFileAccessUnavailableException($"Shizuku is not ready (state: {_shizukuService.State})");

        // pidof exits 0 with the pid on standard output when the process is running, and 1 with nothing when it is not.
        ShizukuCommandResult result = await _commandRunner.RunAsync(["pidof", AzurLaneGame.PackageName], cancellationToken);

        return result.ExitCode == 0;
    }
}
