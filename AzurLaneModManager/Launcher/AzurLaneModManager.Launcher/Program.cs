using System.Reflection;
using AzurLaneModManager.DisplayedTexts;

namespace AzurLaneModManager.Launcher;

/// <summary>
/// Starts the program this launcher was built for, from the release directory the launcher is in, and ends.
/// </summary>
internal static class Program
{
    private const int StartedExitCode = 0;
    private const int NotStartedExitCode = 1;

    private static readonly IReadOnlyDictionary<LaunchedProgram, string> NotStartedTitles = new Dictionary<LaunchedProgram, string>
    {
        [LaunchedProgram.DesktopApp] = DisplayableText.Launcher.DesktopAppNotOpenedTitle,
        [LaunchedProgram.ModServer] = DisplayableText.Launcher.ModServerNotStartedTitle
    };

    private static readonly IReadOnlyDictionary<LaunchedProgram, string> MissingDetails = new Dictionary<LaunchedProgram, string>
    {
        [LaunchedProgram.DesktopApp] = DisplayableText.Launcher.DesktopAppMissingDetail,
        [LaunchedProgram.ModServer] = DisplayableText.Launcher.ModServerMissingDetail
    };

    private static int Main(string[] arguments)
    {
        LaunchedProgram program = ReadLaunchedProgram();
        ErrorMessageBox errorMessageBox = new ErrorMessageBox();

        string? programPath = new LaunchedProgramLocator().Find(AppContext.BaseDirectory, program);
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
