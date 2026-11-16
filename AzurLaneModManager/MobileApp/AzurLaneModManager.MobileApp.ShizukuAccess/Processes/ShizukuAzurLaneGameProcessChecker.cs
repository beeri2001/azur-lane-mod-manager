using AzurLaneModManager.AzurLaneFiles.Processes;
using AzurLaneModManager.AzurLaneFiles;
using AzurLaneModManager.AzurLaneFiles.Exceptions;
using AzurLaneModManager.MobileApp.ShizukuAccess.Commands;
using AzurLaneModManager.MobileApp.ShizukuAccess.Connection;

namespace AzurLaneModManager.MobileApp.ShizukuAccess.Processes;

/// <summary>
/// Checks whether Azur Lane is running through Shizuku, with "pidof" and "dumpsys" run with Shizuku's privileges (an ordinary app cannot see another app's running
///  processes on modern Android).
/// A process without activities, which Android starts in the background for a broadcast or a scheduled job of the game's own, does not count.
/// </summary>
public sealed class ShizukuAzurLaneGameProcessChecker : IAzurLaneGameProcessChecker
{
    private readonly ShizukuService _shizukuService;
    private readonly AndroidProcessDumpReader _dumpReader;
    private readonly ShizukuCommandRunner _commandRunner = new();

    public ShizukuAzurLaneGameProcessChecker(ShizukuService shizukuService, AndroidProcessDumpReader dumpReader)
    {
        _shizukuService = shizukuService;
        _dumpReader = dumpReader;
    }

    public async Task<bool> IsGameRunningAsync(CancellationToken cancellationToken = default)
    {
        if (_shizukuService.State != ShizukuState.Ready)
            throw new AzurLaneFileAccessUnavailableException($"Shizuku is not ready (state: {_shizukuService.State})");

        // pidof exits 0 with the pid on standard output when the process is running, and 1 with nothing when it is not.
        ShizukuCommandResult process = await _commandRunner.RunAsync(["pidof", AzurLaneGame.PackageName], cancellationToken);
        if (process.ExitCode != 0)
            return false;

        // Only a dump that clearly shows the process without activities lets an install go ahead; one this app cannot read counts as running, as the process alone did before.
        ShizukuCommandResult dump = await _commandRunner.RunAsync(["dumpsys", "activity", "processes", AzurLaneGame.PackageName], cancellationToken);

        return _dumpReader.ReadActivities(dump.StandardOutput, AzurLaneGame.PackageName) != AppProcessActivities.NoActivities;
    }
}
