namespace AzurLaneModManager.MobileApp.GameFileImport;

/// <summary>
/// What a scan of the game's files found: the modded files no library mod has, which of them the phone has not sent to the mod server yet, and the game's own layout
///  files of the modded paintings, which are sent with them.
/// </summary>
public sealed class GameFileScanResult
{
    public GameFileScanOutcome Outcome { get; }

    /// <summary>
    /// Every modded file no library mod has, in the order the game's listing gave them; empty when the scan did not run.
    /// </summary>
    public IReadOnlyList<UnknownGameFile> Files { get; }

    /// <summary>
    /// The files of <see cref="Files"/> the phone has not sent yet, or that changed in the game since it sent them: what it offers to send.
    /// </summary>
    public IReadOnlyList<UnknownGameFile> NewFiles { get; }

    /// <summary>
    /// The game's own layout files of the paintings whose layers are among <see cref="Files"/>, sent with those layers as reference files; never offered on their own.
    /// </summary>
    public IReadOnlyList<ReferenceGameFile> ReferenceFiles { get; }

    private GameFileScanResult(GameFileScanOutcome outcome, IReadOnlyList<UnknownGameFile> files, IReadOnlyList<UnknownGameFile> newFiles, IReadOnlyList<ReferenceGameFile> referenceFiles)
    {
        Outcome = outcome;
        Files = files;
        NewFiles = newFiles;
        ReferenceFiles = referenceFiles;
    }

    /// <summary>
    /// The same result, with the files at <paramref name="sentPaths"/> no longer new: they were sent since.
    /// </summary>
    public GameFileScanResult WithoutNew(IReadOnlySet<string> sentPaths)
    {
        IEnumerable<UnknownGameFile> query =
            from file in NewFiles
            where !sentPaths.Contains(file.TargetPath)
            select file;

        return new GameFileScanResult(Outcome, Files, query.ToList(), ReferenceFiles);
    }

    /// <summary>
    /// The same result, with every file new again: what was sent was forgotten.
    /// </summary>
    public GameFileScanResult WithAllNew() =>
        new GameFileScanResult(Outcome, Files, Files, ReferenceFiles);

    public static class Factory
    {
        public static GameFileScanResult Scanned(IReadOnlyList<UnknownGameFile> files, IReadOnlyList<UnknownGameFile> newFiles, IReadOnlyList<ReferenceGameFile> referenceFiles) =>
            new GameFileScanResult(GameFileScanOutcome.Scanned, files, newFiles, referenceFiles);

        public static GameFileScanResult NotScanned(GameFileScanOutcome outcome) =>
            new GameFileScanResult(outcome, [], [], []);
    }
}
