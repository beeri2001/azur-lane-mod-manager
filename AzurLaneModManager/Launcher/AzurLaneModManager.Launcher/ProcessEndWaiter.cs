using System.Diagnostics;

namespace AzurLaneModManager.Launcher;

/// <summary>
/// Waits for the programs a launcher replaces to end, by their process ids.
/// </summary>
public sealed class ProcessEndWaiter
{
    /// <summary>
    /// Waits until every process in <paramref name="processIds"/> has ended, for at most <paramref name="timeout"/> in all.
    /// A process id that no process has (any more) counts as ended.
    /// </summary>
    /// <param name="processIds">The processes to wait for.</param>
    /// <param name="timeout">How long to wait in all.</param>
    /// <returns>Whether they all ended.</returns>
    public bool WaitForEnd(IReadOnlyList<int> processIds, TimeSpan timeout)
    {
        Stopwatch waited = Stopwatch.StartNew();
        foreach (int processId in processIds)
        {
            TimeSpan left = timeout - waited.Elapsed;
            if (!WaitForEnd(processId, left > TimeSpan.Zero ? left : TimeSpan.Zero))
                return false;
        }

        return true;
    }

    private static bool WaitForEnd(int processId, TimeSpan timeout)
    {
        Process process;
        try
        {
            process = Process.GetProcessById(processId);
        }
        catch (ArgumentException)
        {
            return true;
        }

        using (process)
            return process.WaitForExit(timeout);
    }
}
