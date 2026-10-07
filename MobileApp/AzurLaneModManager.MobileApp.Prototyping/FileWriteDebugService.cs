using System.Diagnostics;
using System.Security.Cryptography;
using System.Text;
using AzurLaneModManager.Core.AzurLaneFiles;
using AzurLaneModManager.Core.AzurLaneFiles.Exceptions;

namespace AzurLaneModManager.MobileApp.Prototyping;

/// <summary>
/// Exercises the file writer for debugging: creates a scratch directory inside the game's files directory, writes
/// and replaces a file in it, checks the results by reading them back, tries a few things that must be refused,
/// and removes the scratch directory again.
/// </summary>
public sealed class FileWriteDebugService
{
    private const int FirstContentSize = 2 * 1024 * 1024;
    private const int SecondContentSize = 300 * 1024;
    private const int HoldSeconds = 15;

    private readonly IAzurLaneFileReader _fileReader;
    private readonly IAzurLaneFileWriter _fileWriter;
    private readonly string _gameFilesPath;
    private readonly string _probeDirectoryPath;
    private readonly string _probeFilePath;

    /// <param name="gameFilesPath">The game's files directory; the scratch directory is created inside it.</param>
    public FileWriteDebugService(IAzurLaneFileReader fileReader, IAzurLaneFileWriter fileWriter, string gameFilesPath)
    {
        _fileReader = fileReader;
        _fileWriter = fileWriter;
        _gameFilesPath = gameFilesPath;
        _probeDirectoryPath = $"{gameFilesPath}/alm_probe";
        _probeFilePath = $"{_probeDirectoryPath}/probe.bin";
    }

    /// <summary>
    /// Runs the check and returns a text with one line per step.
    /// </summary>
    public async Task<string> RunAsync()
    {
        StringBuilder report = new();
        report.Append("Write check (scratch directory alm_probe in the game's files):");

        byte[] firstContent = CreateContent(1, FirstContentSize);
        byte[] secondContent = CreateContent(2, SecondContentSize);

        try
        {
            await RunStepAsync(report, "create directory", CreateDirectoryStepAsync);
            await RunStepAsync(report, "create the same directory again", CreateDirectoryAgainStepAsync);
            await RunStepAsync(report, "write 2 MB", WriteFirstContentStepAsync);
            await RunStepAsync(report, "replace with 300 KB", ReplaceWithSecondContentStepAsync);

            await RunRefusedStepAsync<AzurLaneFileNotFoundException>(report, "write into a missing directory", WriteIntoMissingDirectoryStepAsync);
            await RunRefusedStepAsync<AzurLaneFileOperationFailedException>(report, "write over a directory", WriteOverDirectoryStepAsync);
            await RunRefusedStepAsync<AzurLaneFileOperationFailedException>(report, "delete a non-empty directory (not recursive)", DeleteNonEmptyDirectoryStepAsync);
            await RunRefusedStepAsync<AzurLaneFilePathNotAllowedException>(report, "delete the game's files directory", DeleteGameFilesDirectoryStepAsync);

            await RunStepAsync(report, "delete the file", DeleteFileStepAsync);
            await RunStepAsync(report, "delete the file again (idempotent, must not throw)", DeleteFileAgainStepAsync);
            await RunStepAsync(report, "delete the directory", DeleteDirectoryStepAsync);
        }
        finally
        {
            await RemoveProbeDirectoryAsync(report);
        }

        return report.ToString();

        async Task CreateDirectoryStepAsync()
        {
            await _fileWriter.CreateDirectoryAsync(_probeDirectoryPath);
            Require(await _fileReader.DirectoryExistsAsync(_probeDirectoryPath), "the directory does not exist after creating it");
        }

        Task CreateDirectoryAgainStepAsync() => _fileWriter.CreateDirectoryAsync(_probeDirectoryPath);

        Task WriteFirstContentStepAsync() => WriteAndVerifyAsync(firstContent);

        Task ReplaceWithSecondContentStepAsync() => WriteAndVerifyAsync(secondContent);

        Task WriteIntoMissingDirectoryStepAsync() => _fileWriter.WriteAsync($"{_probeDirectoryPath}/missing/probe.bin", new MemoryStream(firstContent));

        Task WriteOverDirectoryStepAsync() => _fileWriter.WriteAsync(_probeDirectoryPath, new MemoryStream(firstContent));

        Task DeleteNonEmptyDirectoryStepAsync() => _fileWriter.DeleteAsync(_probeDirectoryPath);

        Task DeleteGameFilesDirectoryStepAsync() => _fileWriter.DeleteAsync(_gameFilesPath);

        async Task DeleteFileStepAsync()
        {
            await _fileWriter.DeleteAsync(_probeFilePath);
            Require(!await _fileReader.ExistsAsync(_probeFilePath), "the file still exists after deleting it");
        }

        async Task DeleteFileAgainStepAsync()
        {
            await _fileWriter.DeleteAsync(_probeFilePath);
            Require(!await _fileReader.ExistsAsync(_probeFilePath), "the file exists after deleting an already-missing path");
        }

        async Task DeleteDirectoryStepAsync()
        {
            await _fileWriter.DeleteAsync(_probeDirectoryPath);
            Require(!await _fileReader.ExistsAsync(_probeDirectoryPath), "the directory still exists after deleting it");
        }
    }

    /// <summary>
    /// Runs the harder checks and returns a text with one line per step: a write whose data source fails halfway,
    /// a write that gets cancelled, deleting a directory tree, and a file that is kept for a while so it can be
    /// inspected from outside the app. Shizuku can be stopped during that pause to see how the later steps fail.
    /// </summary>
    public async Task<string> RunExtraChecksAsync()
    {
        StringBuilder report = new();
        report.Append("Extra checks (scratch directory alm_probe in the game's files):");

        byte[] originalContent = CreateContent(3, 1024 * 1024);
        byte[] keepContent = CreateContent(4, 64 * 1024);
        byte[] treeContent = CreateContent(5, 10 * 1024);
        string keepFilePath = $"{_probeDirectoryPath}/keep.bin";
        string treePath = $"{_probeDirectoryPath}/tree";
        string treeDirectoryPath = $"{treePath}/a/b";

        try
        {
            await RunStepAsync(report, "remove a leftover scratch directory (if any)", RemoveLeftoverScratchDirectoryStepAsync);
            await RunStepAsync(report, "write a 1 MB file", WriteOneMegabyteFileStepAsync);

            // The source stops with an error halfway. The partial data must not replace the file.
            await RunRefusedStepAsync<AzurLaneFileOperationFailedException>(report, "overwrite it, but the source fails after 512 KB", OverwriteWithFailingSourceStepAsync);
            await RunStepAsync(report, "the file is unchanged and no temporary file is left", VerifyUntouchedStepAsync);

            await RunRefusedStepAsync<System.OperationCanceledException>(report, "overwrite it, but cancel after 300 ms", OverwriteThenCancelStepAsync);
            await RunStepAsync(report, "the file is unchanged and no temporary file is left", VerifyUntouchedStepAsync);

            await RunStepAsync(report, $"write a file and a directory, then hold {HoldSeconds} s for inspection", WriteAndHoldStepAsync);
            await RunStepAsync(report, "delete a directory tree (recursive)", DeleteDirectoryTreeStepAsync);
        }
        finally
        {
            await RemoveProbeDirectoryAsync(report);
        }

        return report.ToString();

        async Task RemoveLeftoverScratchDirectoryStepAsync()
        {
            if (await _fileReader.ExistsAsync(_probeDirectoryPath))
                await _fileWriter.DeleteAsync(_probeDirectoryPath, recursive: true);

            Require(!await _fileReader.ExistsAsync(_probeDirectoryPath), "the scratch directory still exists");
        }

        async Task WriteOneMegabyteFileStepAsync()
        {
            await _fileWriter.CreateDirectoryAsync(_probeDirectoryPath);
            await _fileWriter.WriteAsync(_probeFilePath, new MemoryStream(originalContent));
            await VerifyContentAsync(_probeFilePath, originalContent);
        }

        Task OverwriteWithFailingSourceStepAsync() => _fileWriter.WriteAsync(_probeFilePath, new TestSourceStream(512 * 1024, 0));

        Task VerifyUntouchedStepAsync() => VerifyUntouchedAsync(originalContent);

        async Task OverwriteThenCancelStepAsync()
        {
            // Its own short-lived token, created right as the step starts, rather than a variable captured from
            // an outer scope, so this local function can sit at the bottom of the method like the others.
            using CancellationTokenSource cancellation = new(TimeSpan.FromMilliseconds(300));
            await _fileWriter.WriteAsync(_probeFilePath, new TestSourceStream(null, 20), cancellation.Token);
        }

        async Task WriteAndHoldStepAsync()
        {
            await _fileWriter.WriteAsync(keepFilePath, new MemoryStream(keepContent));
            await _fileWriter.CreateDirectoryAsync($"{_probeDirectoryPath}/keepdir");
            Debug.WriteLine($"[{nameof(FileWriteDebugService)}] Holding {keepFilePath} and keepdir for inspection");

            await Task.Delay(TimeSpan.FromSeconds(HoldSeconds));
            await VerifyContentAsync(keepFilePath, keepContent);
        }

        async Task DeleteDirectoryTreeStepAsync()
        {
            await _fileWriter.CreateDirectoryAsync(treeDirectoryPath);
            await _fileWriter.WriteAsync($"{treeDirectoryPath}/file.bin", new MemoryStream(treeContent));
            await _fileWriter.DeleteAsync(treePath, recursive: true);
            Require(!await _fileReader.ExistsAsync(treePath), "the tree still exists after deleting it");
        }
    }

    private async Task WriteAndVerifyAsync(byte[] content)
    {
        await _fileWriter.WriteAsync(_probeFilePath, new MemoryStream(content));
        await VerifyContentAsync(_probeFilePath, content);

        // Only the file itself may be left behind, not the temporary file the writer uses.
        IReadOnlyList<AzurLaneFileEntry> entries = await _fileReader.ListAsync(_probeDirectoryPath);
        Require(entries.Count == 1, $"the directory holds {entries.Count} entries instead of 1");
        Require(entries[0].Length == content.Length, $"the file is {entries[0].Length} bytes instead of {content.Length}");
    }

    private async Task VerifyContentAsync(string path, byte[] expectedContent)
    {
        byte[] readHash;
        await using (Stream readBack = await _fileReader.OpenReadAsync(path))
            readHash = await SHA256.HashDataAsync(readBack);

        Require(readHash.AsSpan().SequenceEqual(SHA256.HashData(expectedContent)), $"the content of {path} differs from what was written");
    }

    private async Task VerifyUntouchedAsync(byte[] expectedContent)
    {
        await VerifyContentAsync(_probeFilePath, expectedContent);

        IReadOnlyList<AzurLaneFileEntry> entries = await _fileReader.ListAsync(_probeDirectoryPath);
        Require(entries.Count == 1, $"the directory holds {entries.Count} entries instead of 1: {string.Join(", ", entries.Select(entry => entry.Name))}");
    }

    private async Task RemoveProbeDirectoryAsync(StringBuilder report)
    {
        try
        {
            if (await _fileReader.ExistsAsync(_probeDirectoryPath))
            {
                await _fileWriter.DeleteAsync(_probeDirectoryPath, recursive: true);
                report.AppendLine();
                report.Append("cleanup: removed the leftover scratch directory");
            }
        }
        catch (Exception exception)
        {
            Debug.WriteLine($"[{nameof(FileWriteDebugService)}] Cleanup failed: {exception}");
            report.AppendLine();
            report.Append($"cleanup FAILED, remove {_probeDirectoryPath} by hand: {exception.Message}");
        }
    }

    private static async Task RunStepAsync(StringBuilder report, string name, Func<Task> step)
    {
        Stopwatch stopwatch = Stopwatch.StartNew();
        report.AppendLine();

        try
        {
            await step();
            report.Append($"OK {name} ({stopwatch.ElapsedMilliseconds} ms)");
        }
        catch (Exception exception)
        {
            Debug.WriteLine($"[{nameof(FileWriteDebugService)}] Step '{name}' failed: {exception}");
            report.Append($"FAILED {name}: {exception.Message}");
        }
    }

    // A step that has to be refused with one specific exception; it fails when nothing or something else is thrown.
    private static async Task RunRefusedStepAsync<TException>(StringBuilder report, string name, Func<Task> step) where TException : Exception
    {
        report.AppendLine();

        try
        {
            await step();
            report.Append($"FAILED {name}: nothing was refused");
        }
        catch (TException)
        {
            report.Append($"OK {name} (refused with {typeof(TException).Name})");
        }
        catch (Exception exception)
        {
            Debug.WriteLine($"[{nameof(FileWriteDebugService)}] Step '{name}' threw the wrong exception: {exception}");
            report.Append($"FAILED {name}: expected {typeof(TException).Name}, got {exception.GetType().Name}: {exception.Message}");
        }
    }

    private static void Require(bool condition, string message)
    {
        if (!condition)
            throw new InvalidOperationException(message);
    }

    // Random bytes with a fixed seed: the same every run, and long enough to contain every byte value (0x0A, 0x0D, 0x1A ...).
    private static byte[] CreateContent(int seed, int size)
    {
        byte[] content = new byte[size];
        new Random(seed).NextBytes(content);
        return content;
    }

    // Data that arrives slowly and either ends with an error after a number of bytes or never ends, for testing
    // writes that fail or get cancelled while their data is still coming.
    private sealed class TestSourceStream : Stream
    {
        private readonly int? _bytesBeforeFailure;
        private readonly int _delayPerReadMilliseconds;
        private int _bytesRead;

        public TestSourceStream(int? bytesBeforeFailure, int delayPerReadMilliseconds)
        {
            _bytesBeforeFailure = bytesBeforeFailure;
            _delayPerReadMilliseconds = delayPerReadMilliseconds;
        }

        public override bool CanRead => true;

        public override bool CanSeek => false;

        public override bool CanWrite => false;

        public override long Length => throw new NotSupportedException();

        public override long Position
        {
            get => throw new NotSupportedException();
            set => throw new NotSupportedException();
        }

        public override async ValueTask<int> ReadAsync(Memory<byte> buffer, CancellationToken cancellationToken = default)
        {
            if (_bytesBeforeFailure is not null && _bytesRead >= _bytesBeforeFailure)
                throw new IOException("Simulated failure of the data source");

            if (_delayPerReadMilliseconds > 0)
                await Task.Delay(_delayPerReadMilliseconds, cancellationToken);

            int count = Math.Min(buffer.Length, 64 * 1024);
            if (_bytesBeforeFailure is not null)
                count = Math.Min(count, _bytesBeforeFailure.Value - _bytesRead);

            buffer.Span[..count].Fill(0x5A);
            _bytesRead += count;
            return count;
        }

        public override int Read(byte[] buffer, int offset, int count) => throw new NotSupportedException();

        public override void Flush()
        {
        }

        public override long Seek(long offset, SeekOrigin origin) => throw new NotSupportedException();

        public override void SetLength(long value) => throw new NotSupportedException();

        public override void Write(byte[] buffer, int offset, int count) => throw new NotSupportedException();
    }
}
