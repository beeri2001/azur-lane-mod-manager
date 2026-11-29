using System.Text;
using AzurLaneModManager.Releases;

namespace AzurLaneModManager.Launcher;

/// <summary>
/// Replaces one program of a release (the desktop app or the mod server) and its launcher with the new version unpacked into its update directory,
///  Update\DesktopApp\ or Update\Api\, keeping the user's settings files.
/// A journal in the update directory says how far a swap got, so a swap that was cut off is finished, or undone, at the launcher's next start.
/// </summary>
/// <remarks>
/// The launcher is replaced before the journal is written: a swap cut off before that leaves no journal and changes nothing but, perhaps, the launcher;
///  one cut off after it is finished by the new version's launcher, so a journal is only ever read by the version that wrote it.
/// The new launcher stays after a roll back too: it starts the old program as well, and the launcher doing the roll back may be that file.
/// Every step checks what is already done, so finishing a swap repeats none.
/// </remarks>
public sealed class ProgramSwapper
{
    private const string PreviousDirectoryName = "Previous";
    private const string LauncherCopySuffix = ".new";

    // The user's settings, read by both programs; every setting has its default in the code, so the new version needs none of the new files' values.
    private static readonly IReadOnlyList<string> SettingsFileNames = ["appsettings.json", "appsettings.Local.json"];

    private static readonly IReadOnlyDictionary<SwapState, string> StateTexts = new Dictionary<SwapState, string>
    {
        [SwapState.Swapping] = "swapping",
        [SwapState.RollingBack] = "rolling back",
        [SwapState.Done] = "done"
    };

    private static readonly IReadOnlyDictionary<string, SwapState> StatesByText = StateTexts.ToDictionary(stateText => stateText.Value, stateText => stateText.Key);

    private readonly ISwapFileOperations _fileOperations;
    private readonly SwapRetryPolicy _retryPolicy;

    public ProgramSwapper(ISwapFileOperations fileOperations, SwapRetryPolicy retryPolicy)
    {
        _fileOperations = fileOperations;
        _retryPolicy = retryPolicy;
    }

    /// <summary>
    /// Swaps in the new version of <paramref name="program"/>, or finishes a swap of it that was cut off.
    /// The update directory stays, since the launcher applying the update runs from it: the next start deletes it (<see cref="FinishInterrupted"/>).
    /// </summary>
    /// <param name="releaseDirectory">The release directory, with the program's directory and launcher at the top.</param>
    /// <param name="program">The program to swap.</param>
    /// <returns>
    /// <see cref="ProgramSwapResult.Swapped"/>, <see cref="ProgramSwapResult.RolledBack"/> when a file could not be moved, <see cref="ProgramSwapResult.NewVersionMissing"/>,
    ///  or <see cref="ProgramSwapResult.SwapInProgress"/> when another start is swapping it.
    /// </returns>
    /// <exception cref="IOException">Undoing the swap failed too; the journal stays, so the next start tries again.</exception>
    /// <exception cref="UnauthorizedAccessException">Undoing the swap failed too, as for <see cref="IOException"/>.</exception>
    public ProgramSwapResult Apply(string releaseDirectory, LaunchedProgram program)
    {
        SwapPaths paths = new SwapPaths(releaseDirectory, program);
        if (!File.Exists(paths.JournalPath))
        {
            if (!HasNewVersion(paths))
                return ProgramSwapResult.NewVersionMissing;
            if (!TryPrepareSwap(paths))
                return ProgramSwapResult.RolledBack;
        }

        using FileStream? journal = TryOpenJournal(paths, FileMode.OpenOrCreate);
        if (journal is null)
            return ProgramSwapResult.SwapInProgress;

        SwapState state = journal.Length == 0 ? WriteState(journal, SwapState.Swapping) : ReadState(journal);

        return Continue(paths, journal, state);
    }

    /// <summary>
    /// Finishes, or finishes undoing, a swap of <paramref name="program"/> that was cut off, and deletes the update directory of a finished one.
    /// An update directory without a journal (an update not applied yet, or one undone) is left alone.
    /// </summary>
    /// <param name="releaseDirectory">The release directory, with the program's directory and launcher at the top.</param>
    /// <param name="program">The program whose swap to finish.</param>
    /// <returns>
    /// <see cref="ProgramSwapResult.NothingToFinish"/>, <see cref="ProgramSwapResult.Swapped"/>, <see cref="ProgramSwapResult.RolledBack"/>,
    ///  or <see cref="ProgramSwapResult.SwapInProgress"/> when another start is swapping it.
    /// </returns>
    /// <exception cref="IOException">Undoing the swap failed; the journal stays, so the next start tries again.</exception>
    /// <exception cref="UnauthorizedAccessException">Undoing the swap failed, as for <see cref="IOException"/>.</exception>
    public ProgramSwapResult FinishInterrupted(string releaseDirectory, LaunchedProgram program)
    {
        SwapPaths paths = new SwapPaths(releaseDirectory, program);
        if (!File.Exists(paths.JournalPath))
            return ProgramSwapResult.NothingToFinish;

        ProgramSwapResult result;
        using (FileStream? journal = TryOpenJournal(paths, FileMode.Open))
        {
            if (journal is null)
                return File.Exists(paths.JournalPath) ? ProgramSwapResult.SwapInProgress : ProgramSwapResult.NothingToFinish;

            result = Continue(paths, journal, ReadState(journal));
        }

        // The launcher doing this runs from the top of the release, so the update directory, with the previous version in it, can go.
        if (result == ProgramSwapResult.Swapped)
            TryDeleteUpdateDirectory(paths);

        return result;
    }

    // Clears what an earlier update left in Previous\, then puts the new launcher in place: copied next to the old one, then moved over it in one step.
    private bool TryPrepareSwap(SwapPaths paths)
    {
        try
        {
            if (Directory.Exists(paths.PreviousDirectory))
                Retry(() => _fileOperations.DeleteDirectory(paths.PreviousDirectory));

            string launcherCopyPath = paths.LauncherPath + LauncherCopySuffix;
            Retry(() => _fileOperations.CopyFile(paths.NewLauncherPath, launcherCopyPath));
            Retry(() => _fileOperations.MoveFile(launcherCopyPath, paths.LauncherPath));

            return true;
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            return false;
        }
    }

    private ProgramSwapResult Continue(SwapPaths paths, FileStream journal, SwapState state)
    {
        if (state == SwapState.Swapping)
        {
            try
            {
                SwapIn(paths);
                WriteState(journal, SwapState.Done);
            }
            catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
            {
                state = WriteState(journal, SwapState.RollingBack);
            }
        }

        if (state == SwapState.RollingBack)
        {
            RollBack(paths);
            // Without its journal, the update directory is left alone, until the app that asked for the update unpacks one again.
            journal.Dispose();
            File.Delete(paths.JournalPath);

            return ProgramSwapResult.RolledBack;
        }

        return ProgramSwapResult.Swapped;
    }

    private void SwapIn(SwapPaths paths)
    {
        Directory.CreateDirectory(paths.PreviousDirectory);

        if (Directory.Exists(paths.ProgramDirectory) && !Directory.Exists(paths.PreviousProgramDirectory))
            Retry(() => _fileOperations.MoveDirectory(paths.ProgramDirectory, paths.PreviousProgramDirectory));

        if (Directory.Exists(paths.NewProgramDirectory))
            Retry(() => _fileOperations.MoveDirectory(paths.NewProgramDirectory, paths.ProgramDirectory));

        foreach (string settingsFileName in SettingsFileNames)
        {
            string keptPath = Path.Combine(paths.PreviousProgramDirectory, settingsFileName);
            if (File.Exists(keptPath))
                Retry(() => _fileOperations.CopyFile(keptPath, Path.Combine(paths.ProgramDirectory, settingsFileName)));
        }
    }

    private void RollBack(SwapPaths paths)
    {
        if (!Directory.Exists(paths.PreviousProgramDirectory))
            return;

        // The new version is in place when its directory left the update directory.
        if (Directory.Exists(paths.ProgramDirectory) && !Directory.Exists(paths.NewProgramDirectory))
            Retry(() => _fileOperations.MoveDirectory(paths.ProgramDirectory, paths.NewProgramDirectory));
        if (!Directory.Exists(paths.ProgramDirectory))
            Retry(() => _fileOperations.MoveDirectory(paths.PreviousProgramDirectory, paths.ProgramDirectory));
    }

    // The journal goes last, so a directory that cannot be deleted yet (a file held open) is tried again at the next start, while the journal says the swap is done.
    private void TryDeleteUpdateDirectory(SwapPaths paths)
    {
        try
        {
            foreach (string directoryPath in Directory.EnumerateDirectories(paths.UpdateDirectory))
                Retry(() => _fileOperations.DeleteDirectory(directoryPath));
            foreach (string filePath in Directory.EnumerateFiles(paths.UpdateDirectory))
            {
                if (filePath != paths.JournalPath)
                    Retry(() => _fileOperations.DeleteFile(filePath));
            }
            Retry(() => _fileOperations.DeleteDirectory(paths.UpdateDirectory));
            // Not recursive: the other program's update can be in it.
            if (!Directory.EnumerateFileSystemEntries(paths.TopUpdateDirectory).Any())
                Directory.Delete(paths.TopUpdateDirectory, recursive: false);
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
        }
    }

    private static bool HasNewVersion(SwapPaths paths) =>
        Directory.Exists(paths.NewProgramDirectory) && File.Exists(paths.NewLauncherPath);

    // Held open without sharing while the swap goes on, so another start of the launcher waits for it.
    private FileStream? TryOpenJournal(SwapPaths paths, FileMode mode)
    {
        for (int attempt = 1; attempt <= _retryPolicy.Attempts; attempt++)
        {
            try
            {
                return new FileStream(paths.JournalPath, mode, FileAccess.ReadWrite, FileShare.None);
            }
            catch (FileNotFoundException)
            {
                return null;
            }
            catch (IOException)
            {
                if (attempt < _retryPolicy.Attempts)
                    Thread.Sleep(_retryPolicy.Delay);
            }
        }

        return null;
    }

    private static SwapState ReadState(FileStream journal)
    {
        journal.Position = 0;
        using StreamReader reader = new StreamReader(journal, Encoding.UTF8, detectEncodingFromByteOrderMarks: false, leaveOpen: true);
        string text = reader.ReadToEnd().Trim();

        // A journal that was cut off while it was written still means a swap was going on; its steps check what is already done.
        return StatesByText.TryGetValue(text, out SwapState state) ? state : SwapState.Swapping;
    }

    private static SwapState WriteState(FileStream journal, SwapState state)
    {
        byte[] text = Encoding.UTF8.GetBytes(StateTexts[state]);
        journal.SetLength(0);
        journal.Write(text);
        journal.Flush(flushToDisk: true);

        return state;
    }

    // A file just unpacked is often held for a moment (the virus scanner, Windows Error Reporting), so a failed operation is tried again for a while.
    private void Retry(Action operation)
    {
        for (int attempt = 1; ; attempt++)
        {
            try
            {
                operation();

                return;
            }
            catch (Exception exception) when ((exception is IOException or UnauthorizedAccessException) && attempt < _retryPolicy.Attempts)
            {
                Thread.Sleep(_retryPolicy.Delay);
            }
        }
    }

    private enum SwapState
    {
        #region The journal's states

        Swapping = 10,
        RollingBack = 11,
        Done = 12,

        #endregion
    }

    // Where one program's swap reads and writes.
    private sealed class SwapPaths
    {
        public string TopUpdateDirectory { get; }
        public string UpdateDirectory { get; }
        public string PreviousDirectory { get; }
        public string ProgramDirectory { get; }
        public string LauncherPath { get; }
        public string NewProgramDirectory { get; }
        public string NewLauncherPath { get; }
        public string PreviousProgramDirectory { get; }
        public string JournalPath { get; }

        public SwapPaths(string releaseDirectory, LaunchedProgram program)
        {
            string programDirectoryName = ReleaseLayout.ProgramDirectoryNames[program];
            string launcherFileName = ReleaseLayout.LauncherFileNames[program];
            TopUpdateDirectory = Path.Combine(releaseDirectory, ReleaseLayout.UpdateDirectoryName);
            UpdateDirectory = Path.Combine(TopUpdateDirectory, programDirectoryName);
            PreviousDirectory = Path.Combine(UpdateDirectory, PreviousDirectoryName);
            ProgramDirectory = Path.Combine(releaseDirectory, programDirectoryName);
            LauncherPath = Path.Combine(releaseDirectory, launcherFileName);
            NewProgramDirectory = Path.Combine(UpdateDirectory, programDirectoryName);
            NewLauncherPath = Path.Combine(UpdateDirectory, launcherFileName);
            PreviousProgramDirectory = Path.Combine(PreviousDirectory, programDirectoryName);
            JournalPath = Path.Combine(UpdateDirectory, ReleaseLayout.SwapJournalFileName);
        }
    }
}
