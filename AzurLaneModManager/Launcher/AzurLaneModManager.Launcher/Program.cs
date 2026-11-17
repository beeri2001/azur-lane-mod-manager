using System.Reflection;
using AzurLaneModManager.DisplayedTexts;
using AzurLaneModManager.Releases;

namespace AzurLaneModManager.Launcher;

/// <summary>
/// Starts the program this launcher was built for, from the release directory the launcher is in, and ends.
/// With "--apply-update", it runs from the program's update directory instead, and first swaps in the new version unpacked there (<see cref="ProgramSwapper"/>).
/// </summary>
internal static class Program
{
    private const int StartedExitCode = 0;
    private const int NotStartedExitCode = 1;

    // Longer than the mod server's own wait for the requests in progress when it stops (ASP.NET Core's 30 seconds), so a download in progress does not stop the update.
    private static readonly TimeSpan ProcessEndTimeout = TimeSpan.FromSeconds(90);

    // A file just unpacked or just closed is often held for a moment (the virus scanner, Windows Error Reporting).
    private static readonly SwapRetryPolicy SwapRetryPolicy = new SwapRetryPolicy(attempts: 20, delay: TimeSpan.FromMilliseconds(500));

    private static readonly IReadOnlyDictionary<LaunchedProgram, string> NotStartedTitles = new Dictionary<LaunchedProgram, string>
    {
        [LaunchedProgram.DesktopApp] = DisplayableText.Launcher.DesktopAppNotOpenedTitle,
        [LaunchedProgram.ModServer] = DisplayableText.Launcher.ModServerNotStartedTitle
    };

    private static readonly IReadOnlyDictionary<LaunchedProgram, string> NotUpdatedTitles = new Dictionary<LaunchedProgram, string>
    {
        [LaunchedProgram.DesktopApp] = DisplayableText.Launcher.DesktopAppNotUpdatedTitle,
        [LaunchedProgram.ModServer] = DisplayableText.Launcher.ModServerNotUpdatedTitle
    };

    private static readonly IReadOnlyDictionary<LaunchedProgram, string> MissingDetails = new Dictionary<LaunchedProgram, string>
    {
        [LaunchedProgram.DesktopApp] = DisplayableText.Launcher.DesktopAppMissingDetail,
        [LaunchedProgram.ModServer] = DisplayableText.Launcher.ModServerMissingDetail
    };

    private static readonly IReadOnlyDictionary<LaunchedProgram, string> StillRunningDetails = new Dictionary<LaunchedProgram, string>
    {
        [LaunchedProgram.DesktopApp] = DisplayableText.Launcher.DesktopAppStillRunningDetail,
        [LaunchedProgram.ModServer] = DisplayableText.Launcher.ModServerStillRunningDetail
    };

    private static readonly IReadOnlyDictionary<ProgramSwapResult, string> NotUpdatedDetails = new Dictionary<ProgramSwapResult, string>
    {
        [ProgramSwapResult.NewVersionMissing] = DisplayableText.Launcher.UpdateMissingDetail,
        [ProgramSwapResult.SwapInProgress] = DisplayableText.Launcher.UpdateInProgressDetail
    };

    private static int Main(string[] arguments)
    {
        LaunchedProgram program = ReadLaunchedProgram();
        ErrorMessageBox errorMessageBox = new ErrorMessageBox();

        LauncherCommandLine commandLine;
        try
        {
            commandLine = new LauncherCommandLineParser().Parse(arguments);
        }
        catch (FormatException)
        {
            errorMessageBox.Show(NotStartedTitles[program], DisplayableText.Launcher.CommandLineNotValidDetail);

            return NotStartedExitCode;
        }

        // A start after an update waits for the launcher that applied it, which runs from the update directory, so it can be deleted.
        bool processesEnded = new ProcessEndWaiter().WaitForEnd(commandLine.ProcessIdsToWaitFor, ProcessEndTimeout);
        ProgramSwapper swapper = new ProgramSwapper(new DiskSwapFileOperations(), SwapRetryPolicy);
        if (!commandLine.ApplyUpdate)
            return Start(program, commandLine, swapper, errorMessageBox);

        if (!processesEnded)
        {
            errorMessageBox.Show(NotUpdatedTitles[program], StillRunningDetails[program]);

            return NotStartedExitCode;
        }

        return ApplyUpdate(program, commandLine, swapper, errorMessageBox);
    }

    // Every start first finishes a swap that was cut off, so the program is never found half replaced.
    private static int Start(LaunchedProgram program, LauncherCommandLine commandLine, ProgramSwapper swapper, ErrorMessageBox errorMessageBox)
    {
        // As for applying an update: a current directory inside the update directory would keep it from being deleted, or a cut off swap from being finished.
        Environment.CurrentDirectory = AppContext.BaseDirectory;
        try
        {
            if (swapper.FinishInterrupted(AppContext.BaseDirectory, program) == ProgramSwapResult.SwapInProgress)
            {
                errorMessageBox.Show(NotStartedTitles[program], DisplayableText.Launcher.UpdateInProgressDetail);

                return NotStartedExitCode;
            }
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            errorMessageBox.Show(NotStartedTitles[program], DisplayableText.Launcher.NotRolledBackDetail);

            return NotStartedExitCode;
        }

        return StartProgram(program, AppContext.BaseDirectory, commandLine.PassedOnArguments, errorMessageBox);
    }

    // After the swap, the new launcher at the top starts the program: it deletes the update directory this launcher runs from once this one has ended.
    // After a roll back, the old program starts as it was; the app that asked for the update sees that it is still the old version.
    private static int ApplyUpdate(LaunchedProgram program, LauncherCommandLine commandLine, ProgramSwapper swapper, ErrorMessageBox errorMessageBox)
    {
        string releaseDirectory = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "..", ".."));
        // The program that started this launcher may have given it its own directory as the current one, which Windows then refuses to move; the release directory is
        //  never moved.
        Environment.CurrentDirectory = releaseDirectory;
        ProgramSwapResult result;
        try
        {
            result = swapper.Apply(releaseDirectory, program);
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            errorMessageBox.Show(NotUpdatedTitles[program], DisplayableText.Launcher.NotRolledBackDetail);

            return NotStartedExitCode;
        }

        if (result == ProgramSwapResult.RolledBack)
            return StartProgram(program, releaseDirectory, commandLine.PassedOnArguments, errorMessageBox);

        if (result != ProgramSwapResult.Swapped)
        {
            errorMessageBox.Show(NotUpdatedTitles[program], NotUpdatedDetails[result]);

            return NotStartedExitCode;
        }

        string launcherPath = Path.Combine(releaseDirectory, ReleaseLayout.LauncherFileNames[program]);
        string[] launcherArguments = [$"{LauncherArguments.WaitForProcessPrefix}{Environment.ProcessId}", .. commandLine.PassedOnArguments];
        if (!new LaunchedProgramStarter().TryStart(launcherPath, launcherArguments))
        {
            errorMessageBox.Show(NotStartedTitles[program], DisplayableText.Launcher.NotStartedDetail);

            return NotStartedExitCode;
        }

        return StartedExitCode;
    }

    private static int StartProgram(LaunchedProgram program, string releaseDirectory, IReadOnlyList<string> arguments, ErrorMessageBox errorMessageBox)
    {
        string? programPath = new LaunchedProgramLocator().Find(releaseDirectory, program);
        if (programPath is null)
        {
            errorMessageBox.Show(NotStartedTitles[program], MissingDetails[program]);

            return NotStartedExitCode;
        }

        if (!new LaunchedProgramStarter().TryStart(programPath, arguments))
        {
            errorMessageBox.Show(NotStartedTitles[program], DisplayableText.Launcher.NotStartedDetail);

            return NotStartedExitCode;
        }

        return StartedExitCode;
    }

    // Set when the launcher is built; its project only builds with a known value.
    private static LaunchedProgram ReadLaunchedProgram()
    {
        string value = typeof(Program).Assembly.GetCustomAttributes<AssemblyMetadataAttribute>()
            .Single(attribute => attribute.Key == nameof(LaunchedProgram))
            .Value!;

        return Enum.Parse<LaunchedProgram>(value);
    }
}
