using System.ComponentModel;
using System.Diagnostics;
using AzurLaneModManager.Releases;

namespace AzurLaneModManager.Launcher;

/// <summary>
/// Starts the program a launcher found, without waiting for it.
/// </summary>
public sealed class LaunchedProgramStarter
{
    /// <summary>
    /// Starts <paramref name="programPath"/> in its own directory, as when it is started there, with <paramref name="arguments"/>.
    /// </summary>
    /// <param name="programPath">The program to start.</param>
    /// <param name="arguments">The arguments the launcher was given, passed on.</param>
    /// <returns>Whether Windows started it.</returns>
    public bool TryStart(string programPath, IReadOnlyList<string> arguments)
    {
        try
        {
            using Process? process = Process.Start(CreateStartInfo(programPath, arguments));

            return process is not null;
        }
        catch (Win32Exception)
        {
            return false;
        }
    }

    /// <summary>
    /// How <paramref name="programPath"/> is started: in its own directory, with <paramref name="arguments"/>, and told that a launcher started it
    ///  (<see cref="LauncherHandover.StartedByLauncherVariable"/>).
    /// </summary>
    public ProcessStartInfo CreateStartInfo(string programPath, IReadOnlyList<string> arguments)
    {
        ProcessStartInfo startInfo = new ProcessStartInfo(programPath)
        {
            UseShellExecute = false,
            WorkingDirectory = Path.GetDirectoryName(programPath)!
        };
        startInfo.Environment[LauncherHandover.StartedByLauncherVariable] = "1";
        foreach (string argument in arguments)
            startInfo.ArgumentList.Add(argument);

        return startInfo;
    }
}
