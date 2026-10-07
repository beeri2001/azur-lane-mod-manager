using AzurLaneModManager.Core.AzurLaneFiles;
using AzurLaneModManager.Core.AzurLaneFiles.Exceptions;

namespace AzurLaneModManager.MobileApp.ModInstall.Tests.Support;

/// <summary>
/// Says whether Azur Lane is running as the test sets it, or fails the check as if Shizuku were not running.
/// </summary>
internal sealed class FakeGameProcessChecker : IAzurLaneGameProcessChecker
{
    public bool IsRunning { get; set; }

    public bool IsUnavailable { get; set; }

    public Task<bool> IsGameRunningAsync(CancellationToken cancellationToken = default)
    {
        if (IsUnavailable)
            throw new AzurLaneFileAccessUnavailableException("The test made the process check unreachable.");

        return Task.FromResult(IsRunning);
    }
}
