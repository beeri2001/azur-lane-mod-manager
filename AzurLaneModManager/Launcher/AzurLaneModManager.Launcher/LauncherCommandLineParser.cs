using System.Globalization;

namespace AzurLaneModManager.Launcher;

/// <summary>
/// Reads a launcher's command line: its own arguments, which stay the same in every version since a program of one version starts the launcher of the
///  next, and the arguments it passes on.
/// </summary>
public sealed class LauncherCommandLineParser
{
    public const string ApplyUpdateArgument = "--apply-update";
    public const string WaitForProcessPrefix = "--wait-for-process=";

    /// <summary>
    /// Reads <paramref name="arguments"/>.
    /// </summary>
    /// <param name="arguments">The launcher's command line arguments.</param>
    /// <returns>The launcher's arguments, and the ones it passes on.</returns>
    /// <exception cref="FormatException">A process id to wait for is not a positive number.</exception>
    public LauncherCommandLine Parse(IReadOnlyList<string> arguments)
    {
        bool applyUpdate = false;
        List<int> processIds = [];
        List<string> passedOnArguments = [];
        foreach (string argument in arguments)
        {
            if (argument == ApplyUpdateArgument)
                applyUpdate = true;
            else if (argument.StartsWith(WaitForProcessPrefix, StringComparison.Ordinal))
                processIds.Add(ParseProcessId(argument[WaitForProcessPrefix.Length..]));
            else
                passedOnArguments.Add(argument);
        }

        return new LauncherCommandLine(applyUpdate, processIds, passedOnArguments);
    }

    private static int ParseProcessId(string text)
    {
        int processId = int.Parse(text, NumberStyles.None, CultureInfo.InvariantCulture);
        if (processId <= 0)
            throw new FormatException($"A process id must be a positive number, not {processId}.");

        return processId;
    }
}
