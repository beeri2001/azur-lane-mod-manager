using System.Security.Cryptography;
using AzurLaneModManager.AzurLaneFiles.Exceptions;
using AzurLaneModManager.AzurLaneFiles.Files;

namespace AzurLaneModManager.MobileApp.Tests.Support;

/// <summary>
/// The game's files in memory, read and written the way the Shizuku reader and writer do it: a write needs its directory, a delete of something that is not there
///  is no error, and every failure is an <see cref="AzurLaneFileAccessException"/>.
/// A test can make single operations fail, change files behind the installer's back, and hold a read, a write or a delete until it lets it go.
/// </summary>
public sealed class FakeGameFileSystem : IAzurLaneFileReader, IAzurLaneFileWriter
{
    private readonly Lock _lock = new();
    private readonly Dictionary<string, byte[]> _files = new Dictionary<string, byte[]>(StringComparer.Ordinal);
    private readonly Dictionary<string, DateTimeOffset> _lastWriteTimes = new Dictionary<string, DateTimeOffset>(StringComparer.Ordinal);
    private readonly HashSet<string> _directories = new HashSet<string>(StringComparer.Ordinal);
    private readonly HashSet<string> _failingWrites = new HashSet<string>(StringComparer.Ordinal);
    private readonly HashSet<string> _corruptedWrites = new HashSet<string>(StringComparer.Ordinal);
    private readonly HashSet<string> _failingDeletes = new HashSet<string>(StringComparer.Ordinal);
    private readonly Dictionary<string, OperationHold> _heldReads = new Dictionary<string, OperationHold>(StringComparer.Ordinal);
    private readonly Dictionary<string, OperationHold> _heldWrites = new Dictionary<string, OperationHold>(StringComparer.Ordinal);
    private readonly Dictionary<string, OperationHold> _heldDeletes = new Dictionary<string, OperationHold>(StringComparer.Ordinal);
    private readonly List<string> _writtenPaths = [];
    private readonly List<string> _openedPaths = [];
    private readonly List<IReadOnlyList<string>> _hashedPathGroups = [];
    private bool _isUnavailable;

    /// <summary>
    /// Every path written so far, in the order the writes finished.
    /// </summary>
    public IReadOnlyList<string> WrittenPaths
    {
        get
        {
            lock (_lock)
                return _writtenPaths.ToList();
        }
    }

    /// <summary>
    /// Every path opened for reading so far, in the order they were opened.
    /// </summary>
    public IReadOnlyList<string> OpenedPaths
    {
        get
        {
            lock (_lock)
                return _openedPaths.ToList();
        }
    }

    /// <summary>
    /// The paths of every call that hashed files where they are, one group per call, in the order the calls were made.
    /// </summary>
    public IReadOnlyList<IReadOnlyList<string>> HashedPathGroups
    {
        get
        {
            lock (_lock)
                return _hashedPathGroups.ToList();
        }
    }

    /// <summary>
    /// While true, every operation fails as if Shizuku were not running.
    /// </summary>
    public bool IsUnavailable
    {
        get
        {
            lock (_lock)
                return _isUnavailable;
        }
        set
        {
            lock (_lock)
                _isUnavailable = value;
        }
    }

    /// <summary>
    /// The content of a file, or null when there is no file at the path.
    /// </summary>
    public byte[]? GetFile(string path)
    {
        lock (_lock)
            return _files.GetValueOrDefault(path);
    }

    /// <summary>
    /// Puts a file in place without going through the writer, as the game does when it repairs or updates a file.
    /// It counts as written at <paramref name="lastWriteTime"/>, or now when none is given.
    /// </summary>
    public void SetFile(string path, byte[] content, DateTimeOffset? lastWriteTime = null)
    {
        lock (_lock)
        {
            AddDirectoryWithParents(GetParentDirectory(path));
            _files[path] = content;
            _lastWriteTimes[path] = lastWriteTime ?? DateTimeOffset.UtcNow;
        }
    }

    /// <summary>
    /// Takes a file away without going through the writer, as the game does.
    /// </summary>
    public void RemoveFile(string path)
    {
        lock (_lock)
        {
            _files.Remove(path);
            _lastWriteTimes.Remove(path);
        }
    }

    /// <summary>
    /// Writes to this path fail until <see cref="ClearFailures"/>.
    /// </summary>
    public void FailWritesTo(string path)
    {
        lock (_lock)
            _failingWrites.Add(path);
    }

    /// <summary>
    /// Writes to this path store other bytes than they were given (so the hash check after the write fails).
    /// </summary>
    public void CorruptWritesTo(string path)
    {
        lock (_lock)
            _corruptedWrites.Add(path);
    }

    /// <summary>
    /// Deleting this path fails until <see cref="ClearFailures"/>.
    /// </summary>
    public void FailDeletesOf(string path)
    {
        lock (_lock)
            _failingDeletes.Add(path);
    }

    public void ClearFailures()
    {
        lock (_lock)
        {
            _failingWrites.Clear();
            _corruptedWrites.Clear();
            _failingDeletes.Clear();
        }
    }

    /// <summary>
    /// The next read or hash of this path waits until the returned hold is released (or the read is cancelled).
    /// </summary>
    public OperationHold HoldNextReadOf(string path)
    {
        OperationHold hold = new OperationHold();

        lock (_lock)
            _heldReads[path] = hold;

        return hold;
    }

    /// <summary>
    /// The next write to this path waits, after reading its content, until the returned hold is released (or the write is cancelled).
    /// </summary>
    public OperationHold HoldNextWriteTo(string path)
    {
        OperationHold hold = new OperationHold();

        lock (_lock)
            _heldWrites[path] = hold;

        return hold;
    }

    /// <summary>
    /// The next delete of this path waits until the returned hold is released (or the delete is cancelled).
    /// </summary>
    public OperationHold HoldNextDeleteOf(string path)
    {
        OperationHold hold = new OperationHold();

        lock (_lock)
            _heldDeletes[path] = hold;

        return hold;
    }

    public Task<bool> ExistsAsync(string path, CancellationToken cancellationToken = default)
    {
        lock (_lock)
        {
            ThrowIfUnavailable();
            return Task.FromResult(_files.ContainsKey(path) || _directories.Contains(path));
        }
    }

    public Task<bool> DirectoryExistsAsync(string path, CancellationToken cancellationToken = default)
    {
        lock (_lock)
        {
            ThrowIfUnavailable();
            return Task.FromResult(_directories.Contains(path));
        }
    }

    public Task<IReadOnlyList<AzurLaneFileEntry>> ListAsync(string directoryPath, CancellationToken cancellationToken = default)
    {
        lock (_lock)
        {
            ThrowIfUnavailable();

            if (!_directories.Contains(directoryPath))
                throw new AzurLaneFileNotFoundException(directoryPath);

            IEnumerable<AzurLaneFileEntry> fileQuery =
                from file in _files
                where GetParentDirectory(file.Key) == directoryPath
                select new AzurLaneFileEntry(GetName(file.Key), file.Key, false, file.Value.Length, _lastWriteTimes[file.Key]);

            IEnumerable<AzurLaneFileEntry> directoryQuery =
                from directory in _directories
                where directory != directoryPath
                where GetParentDirectory(directory) == directoryPath
                select new AzurLaneFileEntry(GetName(directory), directory, true, 0, DateTimeOffset.UnixEpoch);

            List<AzurLaneFileEntry> entries = fileQuery.Concat(directoryQuery).ToList();
            return Task.FromResult<IReadOnlyList<AzurLaneFileEntry>>(entries);
        }
    }

    public Task<IReadOnlyList<AzurLaneFileEntry>> ListFilesInTreeAsync(string directoryPath, CancellationToken cancellationToken = default)
    {
        lock (_lock)
        {
            ThrowIfUnavailable();

            if (!_directories.Contains(directoryPath))
                throw new AzurLaneFileNotFoundException(directoryPath);

            IEnumerable<AzurLaneFileEntry> query =
                from file in _files
                where file.Key.StartsWith(directoryPath + "/", StringComparison.Ordinal)
                select new AzurLaneFileEntry(GetName(file.Key), file.Key, false, file.Value.Length, _lastWriteTimes[file.Key]);

            List<AzurLaneFileEntry> entries = query.ToList();
            return Task.FromResult<IReadOnlyList<AzurLaneFileEntry>>(entries);
        }
    }

    public async Task<Stream> OpenReadAsync(string path, CancellationToken cancellationToken = default)
    {
        OperationHold? hold;
        lock (_lock)
        {
            ThrowIfUnavailable();
            _openedPaths.Add(path);
            _heldReads.Remove(path, out hold);
        }

        if (hold is not null)
            await hold.WaitAsync(cancellationToken);

        lock (_lock)
        {
            ThrowIfUnavailable();

            if (!_files.TryGetValue(path, out byte[]? content))
                throw new AzurLaneFileNotFoundException(path);

            return new MemoryStream(content, writable: false);
        }
    }

    public async Task<IReadOnlyDictionary<string, string>> HashFilesAsync(IReadOnlyCollection<string> paths, AzurLaneFileHashAlgorithm algorithm,
        CancellationToken cancellationToken = default)
    {
        lock (_lock)
        {
            ThrowIfUnavailable();
            _hashedPathGroups.Add(paths.ToList());
        }

        Dictionary<string, string> hashes = new Dictionary<string, string>(StringComparer.Ordinal);
        foreach (string path in paths)
        {
            OperationHold? hold;
            lock (_lock)
                _heldReads.Remove(path, out hold);

            if (hold is not null)
                await hold.WaitAsync(cancellationToken);

            lock (_lock)
            {
                ThrowIfUnavailable();

                if (_files.TryGetValue(path, out byte[]? content))
                    hashes[path] = Convert.ToHexStringLower(algorithm == AzurLaneFileHashAlgorithm.Md5 ? MD5.HashData(content) : SHA256.HashData(content));
            }
        }

        return hashes;
    }

    public async Task WriteAsync(string path, Stream content, CancellationToken cancellationToken = default)
    {
        MemoryStream buffer = new MemoryStream();
        await content.CopyToAsync(buffer, cancellationToken);
        byte[] bytes = buffer.ToArray();

        OperationHold? hold;
        lock (_lock)
        {
            ThrowIfUnavailable();
            _heldWrites.Remove(path, out hold);
        }

        if (hold is not null)
            await hold.WaitAsync(cancellationToken);

        lock (_lock)
        {
            ThrowIfUnavailable();

            if (_failingWrites.Contains(path))
                throw new AzurLaneFileOperationFailedException("write", $"The test made writing '{path}' fail.");

            if (!_directories.Contains(GetParentDirectory(path)))
                throw new AzurLaneFileNotFoundException(GetParentDirectory(path));

            _files[path] = _corruptedWrites.Contains(path) ? [.. bytes, 0] : bytes;
            _lastWriteTimes[path] = DateTimeOffset.UtcNow;
            _writtenPaths.Add(path);
        }
    }

    public async Task DeleteAsync(string path, bool recursive = false, CancellationToken cancellationToken = default)
    {
        OperationHold? hold;
        lock (_lock)
        {
            ThrowIfUnavailable();
            _heldDeletes.Remove(path, out hold);
        }

        if (hold is not null)
            await hold.WaitAsync(cancellationToken);

        lock (_lock)
        {
            ThrowIfUnavailable();

            if (_failingDeletes.Contains(path))
                throw new AzurLaneFileOperationFailedException("delete", $"The test made deleting '{path}' fail.");

            _files.Remove(path);
            _lastWriteTimes.Remove(path);
        }
    }

    public Task CreateDirectoryAsync(string path, CancellationToken cancellationToken = default)
    {
        lock (_lock)
        {
            ThrowIfUnavailable();
            AddDirectoryWithParents(path);
            return Task.CompletedTask;
        }
    }

    private void ThrowIfUnavailable()
    {
        if (_isUnavailable)
            throw new AzurLaneFileAccessUnavailableException("The test made the game's files unreachable.");
    }

    private void AddDirectoryWithParents(string path)
    {
        string current = path;

        while (current.Length > 0 && _directories.Add(current))
            current = GetParentDirectory(current);
    }

    private static string GetParentDirectory(string path) =>
        path[..Math.Max(path.LastIndexOf('/'), 0)];

    private static string GetName(string path) =>
        path[(path.LastIndexOf('/') + 1)..];

    /// <summary>
    /// A read, write or delete held on its way to the game: <see cref="Reached"/> completes when it gets to the hold, and it goes on once <see cref="Release"/> is called.
    /// </summary>
    public sealed class OperationHold
    {
        private readonly TaskCompletionSource _reached = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        private readonly TaskCompletionSource _released = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);

        public Task Reached => _reached.Task;

        public void Release() =>
            _released.TrySetResult();

        public async Task WaitAsync(CancellationToken cancellationToken)
        {
            _reached.TrySetResult();
            await _released.Task.WaitAsync(cancellationToken);
        }
    }
}
