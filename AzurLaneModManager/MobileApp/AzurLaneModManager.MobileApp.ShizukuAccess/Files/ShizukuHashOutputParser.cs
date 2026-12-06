using AzurLaneModManager.AzurLaneFiles.Exceptions;
using AzurLaneModManager.MobileApp.ShizukuAccess.Commands;

namespace AzurLaneModManager.MobileApp.ShizukuAccess.Files;

/// <summary>
/// Reads the output of the hash commands (sha256sum, md5sum).
/// The output has a line "hash  path" per file, the hash in lowercase hex and the path as it was given.
/// A file that is not there gets a line "command: path: No such file or directory" in the error output instead, and the command goes on with the next file but
///  exits with 1 at the end.
/// </summary>
internal static class ShizukuHashOutputParser
{
    private const string Operation = "hash";
    private const string HashSeparator = "  ";
    private const string NotFoundSuffix = ": No such file or directory";

    /// <summary>
    /// Adds the hash of each file in <paramref name="paths"/> that was there to <paramref name="hashes"/>, by its path.
    /// </summary>
    /// <exception cref="AzurLaneFilePermissionDeniedException">A file could not be read.</exception>
    /// <exception cref="AzurLaneFileOperationFailedException">The command failed for another reason, or its output is not what it should be.</exception>
    public static void Parse(string command, IReadOnlyList<string> paths, ShizukuCommandResult result, Dictionary<string, string> hashes)
    {
        if (result.ExitCode != 0)
            ThrowUnlessOnlyMissingFiles(command, paths, result);

        HashSet<string> requestedPaths = new HashSet<string>(paths, StringComparer.Ordinal);

        foreach (string line in result.StandardOutput.Split('\n', StringSplitOptions.RemoveEmptyEntries))
        {
            int separatorIndex = line.IndexOf(HashSeparator, StringComparison.Ordinal);
            if (separatorIndex <= 0)
                throw UnexpectedLine(line);

            string hash = line[..separatorIndex];
            string path = line[(separatorIndex + HashSeparator.Length)..];

            if (!requestedPaths.Contains(path) || !hash.All(char.IsAsciiHexDigitLower))
                throw UnexpectedLine(line);

            hashes[path] = hash;
        }
    }

    // Every line of the error output names a file that is not there, or the failure is passed on for the first line that does not.
    private static void ThrowUnlessOnlyMissingFiles(string command, IReadOnlyList<string> paths, ShizukuCommandResult result)
    {
        string[] errorLines = result.StandardError.Split('\n', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        if (errorLines.Length == 0)
            throw ShizukuCommandFailure.ToException(DescribePaths(paths), Operation, result);

        string? problem = Array.Find(errorLines, line => !line.EndsWith(NotFoundSuffix, StringComparison.Ordinal));
        if (problem is null)
            return;

        ShizukuCommandResult problemResult = new ShizukuCommandResult(result.ExitCode, result.StandardOutput, problem);
        throw ShizukuCommandFailure.ToException(GetPathOrLine(command, problem), Operation, problemResult);
    }

    // The path in an error line "command: path: reason", or the whole line when it is not in that form.
    private static string GetPathOrLine(string command, string line)
    {
        string prefix = command + ": ";
        int reasonIndex = line.LastIndexOf(": ", StringComparison.Ordinal);
        if (!line.StartsWith(prefix, StringComparison.Ordinal) || reasonIndex < prefix.Length)
            return line;

        return line[prefix.Length..reasonIndex];
    }

    private static string DescribePaths(IReadOnlyList<string> paths) =>
        paths.Count == 1 ? paths[0] : $"{paths[0]} and {paths.Count - 1} more";

    private static AzurLaneFileOperationFailedException UnexpectedLine(string line) =>
        new AzurLaneFileOperationFailedException(Operation, $"unexpected hash line: {line}");
}
