using System.Diagnostics;

namespace AzurLaneModManager.Launcher.Tests;

public sealed class ProcessEndWaiterTests
{
    private static readonly TimeSpan LongTimeout = TimeSpan.FromMinutes(1);

    private readonly ProcessEndWaiter _waiter = new ProcessEndWaiter();

    [Fact]
    public void NoProcessesHaveEnded() =>
        Assert.True(_waiter.WaitForEnd([], LongTimeout));

    [Fact]
    public void AProcessThatHasEndedHasEnded()
    {
        int processId;
        using (Process process = StartWaitingProcess())
        {
            processId = process.Id;
            process.StandardInput.Close();
            process.WaitForExit();
        }

        Assert.True(_waiter.WaitForEnd([processId], LongTimeout));
    }

    [Fact]
    public void AProcessThatDoesNotEndIsNotWaitedForPastTheTimeout()
    {
        using Process process = StartWaitingProcess();
        try
        {
            Assert.False(_waiter.WaitForEnd([process.Id], TimeSpan.Zero));
        }
        finally
        {
            process.StandardInput.Close();
            process.WaitForExit();
        }
    }

    [Fact]
    public async Task AProcessThatEndsWhileWaitedForHasEnded()
    {
        using Process process = StartWaitingProcess();
        Task<bool> waiting = Task.Run(() => _waiter.WaitForEnd([process.Id], LongTimeout));

        process.StandardInput.Close();

        Assert.True(await waiting);
    }

    [Fact]
    public void OneProcessThatDoesNotEndIsEnoughToTimeOut()
    {
        using Process endedProcess = StartWaitingProcess();
        using Process waitingProcess = StartWaitingProcess();
        endedProcess.StandardInput.Close();
        endedProcess.WaitForExit();
        try
        {
            Assert.False(_waiter.WaitForEnd([endedProcess.Id, waitingProcess.Id], TimeSpan.Zero));
        }
        finally
        {
            waitingProcess.StandardInput.Close();
            waitingProcess.WaitForExit();
        }
    }

    // A command prompt reading its input ends only when the input is closed.
    private static Process StartWaitingProcess()
    {
        ProcessStartInfo startInfo = new ProcessStartInfo("cmd.exe")
        {
            UseShellExecute = false,
            CreateNoWindow = true,
            RedirectStandardInput = true,
            RedirectStandardOutput = true
        };

        return Process.Start(startInfo)!;
    }
}
