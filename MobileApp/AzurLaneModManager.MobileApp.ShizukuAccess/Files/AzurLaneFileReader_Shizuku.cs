using AzurLaneModManager.Core.AzurLaneFiles;
using AzurLaneModManager.Core.AzurLaneFiles.Exceptions;
using AzurLaneModManager.MobileApp.ShizukuAccess.Commands;
using AzurLaneModManager.MobileApp.ShizukuAccess.Connection;

namespace AzurLaneModManager.MobileApp.ShizukuAccess.Files;

/// <summary>
/// Reads Azur Lane files through Shizuku, using ordinary commands (find, test, cat) run with Shizuku's privileges.
/// Paths are checked by the path guard before anything is run.
/// </summary>
public sealed class AzurLaneFileReader_Shizuku : IAzurLaneFileReader
{
    private readonly ShizukuFileCommandExecutor _executor;
    private readonly AzurLaneFilePathGuard _pathGuard;
    private readonly ShizukuCommandRunner _commandRunner = new();

    public AzurLaneFileReader_Shizuku(ShizukuService shizukuService, AzurLaneFilePathGuard pathGuard)
    {
        _executor = new ShizukuFileCommandExecutor(shizukuService);
        _pathGuard = pathGuard;
    }

    public Task<bool> ExistsAsync(string path, CancellationToken cancellationToken = default) =>
        TestAsync("-e", path, cancellationToken);

    public Task<bool> DirectoryExistsAsync(string path, CancellationToken cancellationToken = default) =>
        TestAsync("-d", path, cancellationToken);

    public async Task<IReadOnlyList<AzurLaneFileEntry>> ListAsync(string directoryPath, CancellationToken cancellationToken = default)
    {
        string allowedPath = _pathGuard.Validate(directoryPath);

        // One call lists the whole directory. Each kind of entry prints its own label ("d" or "f", which
        // ShizukuListingParser reads back), then its size and name.
        string[] arguments =
        [
            "find", allowedPath, "-maxdepth", "1", "-mindepth", "1",
            "(", "-type", "d", "-printf", @"d|%s|%f\n", ")",
            "-o",
            "(", "-type", "f", "-printf", @"f|%s|%f\n", ")"
        ];

        ShizukuCommandResult result = await _executor.ExecuteAsync(ListCommandAsync);
        if (result.ExitCode != 0)
            throw ShizukuCommandFailure.ToException(allowedPath, "list", result);

        return ShizukuListingParser.Parse(allowedPath, result.StandardOutput);

        Task<ShizukuCommandResult> ListCommandAsync() =>
            _commandRunner.RunAsync(arguments, cancellationToken);
    }

    public Task<Stream> OpenReadAsync(string path, CancellationToken cancellationToken = default)
    {
        string allowedPath = _pathGuard.Validate(path);

        return _executor.ExecuteAsync(StartStreamingAsync);

        Task<Stream> StartStreamingAsync() =>
            Task.FromResult(_commandRunner.StartStreaming(["cat", allowedPath], allowedPath, _executor.Translate));
    }

    private async Task<bool> TestAsync(string option, string path, CancellationToken cancellationToken)
    {
        string allowedPath = _pathGuard.Validate(path);

        ShizukuCommandResult result = await _executor.ExecuteAsync(TestCommandAsync);
        if (result.ExitCode == 0)
            return true;

        // "test" exits with 1 when the answer is no, and with anything else when it could not check.
        if (result.ExitCode == 1)
            return false;

        throw ShizukuCommandFailure.ToException(allowedPath, "exists", result);

        Task<ShizukuCommandResult> TestCommandAsync() =>
            _commandRunner.RunAsync(["test", option, allowedPath], cancellationToken);
    }
}
