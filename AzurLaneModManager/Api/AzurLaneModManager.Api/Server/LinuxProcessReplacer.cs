using System.ComponentModel;
using System.Runtime.InteropServices;

namespace AzurLaneModManager.Api.Server;

/// <summary>
/// Replaces the running process with another program, as Linux's "exec" does.
/// The process id stays the same, so a service manager or a terminal keeps following it.
/// </summary>
public sealed partial class LinuxProcessReplacer
{
    /// <summary>
    /// Runs <paramref name="programPath"/> in place of this program, which ends without running anything more; it only returns by throwing.
    /// </summary>
    /// <param name="programPath">The program's full path.</param>
    /// <param name="arguments">Its arguments, without the program's own name.</param>
    /// <exception cref="Win32Exception">Linux could not start the program; this one runs on.</exception>
    public void Replace(string programPath, IReadOnlyList<string> arguments)
    {
        // The first argument is the program's own name, and a null ends the list.
        string?[] argumentList = [programPath, .. arguments, null];
        Execute(programPath, argumentList);

        throw new Win32Exception(Marshal.GetLastPInvokeError());
    }

    [LibraryImport("libc", EntryPoint = "execv", SetLastError = true, StringMarshalling = StringMarshalling.Utf8)]
    private static partial int Execute(string programPath, string?[] arguments);
}
