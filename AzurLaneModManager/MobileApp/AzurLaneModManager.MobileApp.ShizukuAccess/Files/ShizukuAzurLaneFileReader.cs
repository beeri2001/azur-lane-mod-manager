using AzurLaneModManager.AzurLaneFiles.Files;
using AzurLaneModManager.MobileApp.ShizukuAccess.Commands;
using AzurLaneModManager.MobileApp.ShizukuAccess.Connection;

namespace AzurLaneModManager.MobileApp.ShizukuAccess.Files;

/// <summary>
/// Reads Azur Lane files through Shizuku, using ordinary commands (find, test, cat, sha256sum, md5sum) run with Shizuku's privileges.
/// Paths are checked by the path guard before anything is run.
/// </summary>
public sealed class ShizukuAzurLaneFileReader : IAzurLaneFileReader
{
    // How many characters of paths one hash command gets: far less than a command line may hold, and still a whole mod's files in most cases.
    private const int HashedPathCharactersPerCommand = 64 * 1024;

    // A hash command reads every file it is given, which for a large mod on a slow phone takes far longer than the runner's usual limit.
    private static readonly TimeSpan HashCommandTimeout = TimeSpan.FromMinutes(10);

    private static readonly IReadOnlyDictionary<AzurLaneFileHashAlgorithm, string> HashCommands = new Dictionary<AzurLaneFileHashAlgorithm, string>
    {
        { AzurLaneFileHashAlgorithm.Sha256, "sha256sum" },
        { AzurLaneFileHashAlgorithm.Md5, "md5sum" }
    };

    private readonly ShizukuFileCommandExecutor _executor;
    private readonly AzurLaneFilePathGuard _pathGuard;
    private readonly ShizukuCommandRunner _commandRunner = new();

    public ShizukuAzurLaneFileReader(ShizukuService shizukuService, AzurLaneFilePathGuard pathGuard)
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

        // One call lists the whole directory.
        // Each kind of entry prints its own label ("d" or "f", which ShizukuListingParser reads back), then its size, the time it was last written and its name.
        string[] arguments =
        [
            "find", allowedPath, "-maxdepth", "1", "-mindepth", "1",
            "(", "-type", "d", "-printf", @"d|%s|%T@|%f\n", ")",
            "-o",
            "(", "-type", "f", "-printf", @"f|%s|%T@|%f\n", ")"
        ];

        ShizukuCommandResult result = await _executor.ExecuteAsync(ListCommandAsync);
        if (result.ExitCode != 0)
            throw ShizukuCommandFailure.ToException(allowedPath, "list", result);

        return ShizukuListingParser.Parse(allowedPath, result.StandardOutput);

        Task<ShizukuCommandResult> ListCommandAsync() =>
            _commandRunner.RunAsync(arguments, cancellationToken);
    }

    public async Task<IReadOnlyList<AzurLaneFileEntry>> ListFilesInTreeAsync(string directoryPath, CancellationToken cancellationToken = default)
    {
        string allowedPath = _pathGuard.Validate(directoryPath);

        // One call lists every file in the tree: its size, the time it was last written and its path relative to the directory.
        string[] arguments = ["find", allowedPath, "-type", "f", "-printf", @"%s|%T@|%P\n"];

        ShizukuCommandResult result = await _executor.ExecuteAsync(ListCommandAsync);
        if (result.ExitCode != 0)
            throw ShizukuCommandFailure.ToException(allowedPath, "list", result);

        return ShizukuListingParser.ParseTree(allowedPath, result.StandardOutput);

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

    public async Task<IReadOnlyDictionary<string, string>> HashFilesAsync(IReadOnlyCollection<string> paths, AzurLaneFileHashAlgorithm algorithm,
        CancellationToken cancellationToken = default)
    {
        // The commands get the paths as the path guard returns them; the result names each file by its path as given.
        Dictionary<string, string> givenPathsByAllowedPath = new Dictionary<string, string>(StringComparer.Ordinal);
        foreach (string path in paths)
            givenPathsByAllowedPath[_pathGuard.Validate(path)] = path;

        string command = HashCommands[algorithm];
        Dictionary<string, string> hashesByAllowedPath = new Dictionary<string, string>(StringComparer.Ordinal);

        // The files are hashed where they are, so only the hashes come back; many files share one command.
        foreach (IReadOnlyList<string> batch in SplitIntoBatches(givenPathsByAllowedPath.Keys.ToList()))
        {
            ShizukuCommandResult result = await _executor.ExecuteAsync(HashCommandAsync);
            ShizukuHashOutputParser.Parse(command, batch, result, hashesByAllowedPath);

            Task<ShizukuCommandResult> HashCommandAsync() =>
                _commandRunner.RunAsync([command, .. batch], cancellationToken, HashCommandTimeout);
        }

        IEnumerable<KeyValuePair<string, string>> hashQuery =
            from hash in hashesByAllowedPath
            select new KeyValuePair<string, string>(givenPathsByAllowedPath[hash.Key], hash.Value);

        Dictionary<string, string> hashes = new Dictionary<string, string>(hashQuery, StringComparer.Ordinal);

        return hashes;
    }

    // The paths in their order, in batches of at most HashedPathCharactersPerCommand characters, or of a single longer path.
    private static IEnumerable<IReadOnlyList<string>> SplitIntoBatches(IReadOnlyList<string> paths)
    {
        List<string> batch = [];
        int batchLength = 0;

        foreach (string path in paths)
        {
            if (batch.Count > 0 && batchLength + path.Length > HashedPathCharactersPerCommand)
            {
                yield return batch;
                batch = [];
                batchLength = 0;
            }

            batch.Add(path);
            batchLength += path.Length;
        }

        if (batch.Count > 0)
            yield return batch;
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
