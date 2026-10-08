namespace AzurLaneModManager.MobileApp.ShizukuAccess.Commands;

/// <summary>
/// What a command run through Shizuku produced.
/// </summary>
internal sealed record ShizukuCommandResult
{
    public int ExitCode { get; }

    public string StandardOutput { get; }

    public string StandardError { get; }

    public ShizukuCommandResult(int exitCode, string standardOutput, string standardError)
    {
        ExitCode = exitCode;
        StandardOutput = standardOutput;
        StandardError = standardError;
    }
}
