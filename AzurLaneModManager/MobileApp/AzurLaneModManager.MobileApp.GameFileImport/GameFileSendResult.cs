namespace AzurLaneModManager.MobileApp.GameFileImport;

/// <summary>
/// How sending the modded files to the mod server went: why it ended, and which files arrived.
/// A file that arrived is remembered as sent (<see cref="Mods.Install.SentGameFile"/>), so it is not offered again; one that did not is offered at the next scan.
/// </summary>
public sealed class GameFileSendResult
{
    public GameFileSendOutcome Outcome { get; }

    /// <summary>
    /// The target paths of the files that arrived, in the order they were sent.
    /// </summary>
    public IReadOnlyList<string> SentPaths { get; }

    /// <summary>
    /// How many files were tried but did not arrive: the file was gone from the game, could not be read, or the mod server refused it or stored something else.
    /// </summary>
    public int FailedCount { get; }

    private GameFileSendResult(GameFileSendOutcome outcome, IReadOnlyList<string> sentPaths, int failedCount)
    {
        Outcome = outcome;
        SentPaths = sentPaths;
        FailedCount = failedCount;
    }

    public static class Factory
    {
        public static GameFileSendResult Ended(GameFileSendOutcome outcome, IReadOnlyList<string> sentPaths, int failedCount) =>
            new GameFileSendResult(outcome, sentPaths, failedCount);

        public static GameFileSendResult NotSent(GameFileSendOutcome outcome) =>
            new GameFileSendResult(outcome, [], 0);
    }
}
