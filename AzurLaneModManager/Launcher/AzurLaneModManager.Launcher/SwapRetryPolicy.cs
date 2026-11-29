namespace AzurLaneModManager.Launcher;

/// <summary>
/// How often a <see cref="ProgramSwapper"/> tries a file operation that fails on a file held open, and how long it waits in between.
/// </summary>
public sealed class SwapRetryPolicy
{
    public int Attempts { get; }

    public TimeSpan Delay { get; }

    /// <param name="attempts">How often an operation is tried in all; at least 1.</param>
    /// <param name="delay">The wait between two tries.</param>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="attempts"/> is below 1.</exception>
    public SwapRetryPolicy(int attempts, TimeSpan delay)
    {
        ArgumentOutOfRangeException.ThrowIfLessThan(attempts, 1);

        Attempts = attempts;
        Delay = delay;
    }
}
