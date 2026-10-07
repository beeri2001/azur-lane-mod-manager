using System.Diagnostics;
using System.Security.Cryptography;
using System.Text;
using AzurLaneModManager.Core.AzurLaneFiles;
using AzurLaneModManager.Core.AzurLaneFiles.Exceptions;

namespace AzurLaneModManager.MobileApp.Prototyping;

/// <summary>
/// Exercises the reader and writer from multiple tasks at once, to check whether concurrent operations are safe:
/// several reads of the same file, several reads of different files, several writes to the same file (only one
/// should succeed, per <see cref="AzurLaneFileWriteInProgressException"/>), and several writes to different files.
/// </summary>
public sealed class ConcurrencyDebugService
{
    private const int WriteContentSize = 256 * 1024;

    private readonly IAzurLaneFileReader _fileReader;
    private readonly IAzurLaneFileWriter _fileWriter;
    private readonly string _sampleReadDirectoryPath;
    private readonly string _probeDirectoryPath;

    /// <param name="fileReader">The same reader the rest of the app uses.</param>
    /// <param name="fileWriter">The same writer the rest of the app uses; its in-progress-path guard is per instance, so this must be the shared one.</param>
    /// <param name="sampleReadDirectoryPath">A small, real, read-only directory to pick sample files from for the read test.</param>
    /// <param name="gameFilesPath">The game's files directory; the scratch directory for the write test is created inside it.</param>
    public ConcurrencyDebugService(IAzurLaneFileReader fileReader, IAzurLaneFileWriter fileWriter, string sampleReadDirectoryPath, string gameFilesPath)
    {
        _fileReader = fileReader;
        _fileWriter = fileWriter;
        _sampleReadDirectoryPath = sampleReadDirectoryPath;
        _probeDirectoryPath = $"{gameFilesPath}/alm_probe";
    }

    /// <summary>
    /// Reads two real files: twice each, concurrently with each other, so two of the four reads target the
    /// same file and two target a different file, all running at the same time.
    /// </summary>
    public async Task<string> RunConcurrentReadsAsync()
    {
        StringBuilder report = new();
        report.Append("Concurrent reads:");

        try
        {
            IReadOnlyList<AzurLaneFileEntry> entries = await _fileReader.ListAsync(_sampleReadDirectoryPath);
            List<AzurLaneFileEntry> files = entries.Where(entry => !entry.IsDirectory).Take(2).ToList();
            if (files.Count < 2)
                throw new InvalidOperationException($"{_sampleReadDirectoryPath} needs at least 2 files, found {files.Count}");

            string pathA = files[0].FullPath;
            string pathB = files[1].FullPath;
            report.AppendLine();
            report.Append($"file A: {pathA}");
            report.AppendLine();
            report.Append($"file B: {pathB}");

            string referenceHashA = await HashFileAsync(pathA);
            string referenceHashB = await HashFileAsync(pathB);

            Task<string> readA1 = Task.Run(() => HashFileAsync(pathA));
            Task<string> readA2 = Task.Run(() => HashFileAsync(pathA));
            Task<string> readB1 = Task.Run(() => HashFileAsync(pathB));
            Task<string> readB2 = Task.Run(() => HashFileAsync(pathB));

            string[] hashes = await Task.WhenAll(readA1, readA2, readB1, readB2);

            report.AppendLine();
            report.Append(hashes[0] == referenceHashA && hashes[1] == referenceHashA
                ? "OK two concurrent reads of file A both matched the reference hash"
                : $"FAILED concurrent reads of file A: got {hashes[0][..12]} and {hashes[1][..12]}, expected {referenceHashA[..12]}");

            report.AppendLine();
            report.Append(hashes[2] == referenceHashB && hashes[3] == referenceHashB
                ? "OK two concurrent reads of file B (at the same time as file A) both matched the reference hash"
                : $"FAILED concurrent reads of file B: got {hashes[2][..12]} and {hashes[3][..12]}, expected {referenceHashB[..12]}");
        }
        catch (Exception exception)
        {
            Debug.WriteLine($"[{nameof(ConcurrencyDebugService)}] Concurrent reads failed: {exception}");
            report.AppendLine();
            report.Append($"FAILED: {exception.Message}");
        }

        return report.ToString();

        async Task<string> HashFileAsync(string path)
        {
            await using Stream stream = await _fileReader.OpenReadAsync(path);
            byte[] hash = await SHA256.HashDataAsync(stream);
            return Convert.ToHexString(hash).ToLowerInvariant();
        }
    }

    /// <summary>
    /// Writes to the same path twice at once (exactly one must succeed, the other must be refused with
    /// <see cref="AzurLaneFileWriteInProgressException"/>) and to two different paths at the same time
    /// (both must succeed), then writes to the first path again afterwards to check the guard was released.
    /// </summary>
    public async Task<string> RunConcurrentWritesAsync()
    {
        StringBuilder report = new();
        report.Append("Concurrent writes (scratch directory alm_probe in the game's files):");

        string sharedPath = $"{_probeDirectoryPath}/concurrent_shared.bin";
        string pathC = $"{_probeDirectoryPath}/concurrent_c.bin";
        string pathD = $"{_probeDirectoryPath}/concurrent_d.bin";

        try
        {
            await _fileWriter.CreateDirectoryAsync(_probeDirectoryPath);

            byte[] contentShared1 = CreateContent(11, WriteContentSize);
            byte[] contentShared2 = CreateContent(12, WriteContentSize);
            byte[] contentC = CreateContent(13, WriteContentSize);
            byte[] contentD = CreateContent(14, WriteContentSize);

            Task<AttemptResult> writeShared1 = Task.Run(() => TryWriteAsync(sharedPath, contentShared1));
            Task<AttemptResult> writeShared2 = Task.Run(() => TryWriteAsync(sharedPath, contentShared2));
            Task<AttemptResult> writeC = Task.Run(() => TryWriteAsync(pathC, contentC));
            Task<AttemptResult> writeD = Task.Run(() => TryWriteAsync(pathD, contentD));

            AttemptResult[] results = await Task.WhenAll(writeShared1, writeShared2, writeC, writeD);
            AttemptResult sharedResult1 = results[0];
            AttemptResult sharedResult2 = results[1];
            AttemptResult resultC = results[2];
            AttemptResult resultD = results[3];

            report.AppendLine();
            report.Append(DescribeSharedPathOutcome(sharedResult1, sharedResult2));

            report.AppendLine();
            report.Append(resultC.Succeeded && resultD.Succeeded
                ? "OK both concurrent writes to different paths succeeded"
                : $"FAILED concurrent writes to different paths: C {DescribeAttempt(resultC)}, D {DescribeAttempt(resultD)}");

            byte[] winningContent = sharedResult1.Succeeded ? contentShared1 : contentShared2;
            report.AppendLine();
            report.Append(await MatchesContentAsync(sharedPath, winningContent)
                ? "OK the shared path holds exactly the content of whichever write succeeded"
                : "FAILED the shared path does not match the content of the write that succeeded");

            report.AppendLine();
            report.Append(await MatchesContentAsync(pathC, contentC) && await MatchesContentAsync(pathD, contentD)
                ? "OK both different-path files hold their own content"
                : "FAILED at least one different-path file does not hold its own content");

            byte[] contentAfterRelease = CreateContent(15, WriteContentSize);
            await _fileWriter.WriteAsync(sharedPath, new MemoryStream(contentAfterRelease));
            report.AppendLine();
            report.Append(await MatchesContentAsync(sharedPath, contentAfterRelease)
                ? "OK a write to the same path after the burst succeeded (the guard was released)"
                : "FAILED a write to the same path after the burst did not take effect");
        }
        catch (Exception exception)
        {
            Debug.WriteLine($"[{nameof(ConcurrencyDebugService)}] Concurrent writes failed: {exception}");
            report.AppendLine();
            report.Append($"FAILED: {exception.Message}");
        }
        finally
        {
            await RemoveProbeDirectoryQuietlyAsync(report);
        }

        return report.ToString();

        Task<AttemptResult> TryWriteAsync(string path, byte[] content) => AttemptAsync(() => _fileWriter.WriteAsync(path, new MemoryStream(content)));
    }

    /// <summary>
    /// Races a write and a delete against the same path, several times, to see what today's actual behavior is
    /// when they overlap: whether the delete ever fails (it should not, deleting is idempotent) and whether the
    /// end state is ever anything other than "gone" or "exactly the new write's content" (which would mean
    /// corruption, not just an unsurprising timing outcome).
    /// </summary>
    public async Task<string> RunConcurrentWriteAndDeleteAsync()
    {
        const int iterations = 5;

        StringBuilder report = new();
        report.Append($"Concurrent write + delete, same path, {iterations} attempts (scratch directory alm_probe):");

        try
        {
            await _fileWriter.CreateDirectoryAsync(_probeDirectoryPath);

            for (int i = 0; i < iterations; i++)
                await RunOneRaceAsync(i);
        }
        catch (Exception exception)
        {
            Debug.WriteLine($"[{nameof(ConcurrencyDebugService)}] Concurrent write+delete failed: {exception}");
            report.AppendLine();
            report.Append($"FAILED: {exception.Message}");
        }
        finally
        {
            await RemoveProbeDirectoryQuietlyAsync(report);
        }

        return report.ToString();

        async Task RunOneRaceAsync(int index)
        {
            string path = $"{_probeDirectoryPath}/concurrent_write_delete_{index}.bin";
            byte[] seedContent = CreateContent(100 + index, WriteContentSize);
            byte[] newContent = CreateContent(200 + index, WriteContentSize);

            // Seed an existing file first, so the race is over an existing path, not just "does it get created".
            await _fileWriter.WriteAsync(path, new MemoryStream(seedContent));

            Task<AttemptResult> writeTask = Task.Run(() => AttemptAsync(() => _fileWriter.WriteAsync(path, new MemoryStream(newContent))));
            Task<AttemptResult> deleteTask = Task.Run(() => AttemptAsync(() => _fileWriter.DeleteAsync(path)));

            AttemptResult writeResult = await writeTask;
            AttemptResult deleteResult = await deleteTask;

            string finalState;
            if (!await _fileReader.ExistsAsync(path))
                finalState = "gone";
            else if (await MatchesContentAsync(path, newContent))
                finalState = "new content";
            else if (await MatchesContentAsync(path, seedContent))
                finalState = "UNEXPECTED: still the seed content";
            else
                finalState = "UNEXPECTED: neither the seed nor the new content (corrupted)";

            bool deleteBehavedIdempotently = deleteResult.Succeeded;
            bool endStateIsSane = finalState is "gone" or "new content";

            report.AppendLine();
            report.Append(deleteBehavedIdempotently && endStateIsSane
                ? $"OK #{index}: write {DescribeAttempt(writeResult)}, delete succeeded (idempotent), final state: {finalState}"
                : $"FAILED #{index}: write {DescribeAttempt(writeResult)}, delete {DescribeAttempt(deleteResult)}, final state: {finalState}");
        }
    }

    private static string DescribeSharedPathOutcome(AttemptResult first, AttemptResult second)
    {
        bool exactlyOneSucceeded = first.Succeeded != second.Succeeded;
        bool refusedWasInProgress = (first.Succeeded ? second : first).ExceptionType == nameof(AzurLaneFileWriteInProgressException);

        return exactlyOneSucceeded && refusedWasInProgress
            ? $"OK exactly one of the two concurrent writes to the same path succeeded, the other was refused with {nameof(AzurLaneFileWriteInProgressException)}"
            : $"FAILED concurrent writes to the same path: first {DescribeAttempt(first)}, second {DescribeAttempt(second)}";
    }

    private static string DescribeAttempt(AttemptResult result)
    {
        return result.Succeeded ? "succeeded" : $"failed with {result.ExceptionType}";
    }

    private static async Task<AttemptResult> AttemptAsync(Func<Task> operation)
    {
        try
        {
            await operation();
            return new AttemptResult(true, null);
        }
        catch (Exception exception)
        {
            return new AttemptResult(false, exception.GetType().Name);
        }
    }

    private async Task<bool> MatchesContentAsync(string path, byte[] expectedContent)
    {
        byte[] actualHash;
        await using (Stream stream = await _fileReader.OpenReadAsync(path))
            actualHash = await SHA256.HashDataAsync(stream);

        return actualHash.AsSpan().SequenceEqual(SHA256.HashData(expectedContent));
    }

    private async Task RemoveProbeDirectoryQuietlyAsync(StringBuilder report)
    {
        try
        {
            if (await _fileReader.ExistsAsync(_probeDirectoryPath))
            {
                await _fileWriter.DeleteAsync(_probeDirectoryPath, recursive: true);
                report.AppendLine();
                report.Append("cleanup: removed the scratch directory");
            }
        }
        catch (Exception exception)
        {
            Debug.WriteLine($"[{nameof(ConcurrencyDebugService)}] Cleanup failed: {exception}");
            report.AppendLine();
            report.Append($"cleanup FAILED, remove {_probeDirectoryPath} by hand: {exception.Message}");
        }
    }

    // Random bytes with a fixed seed: the same every run, long enough that a wrong/partial write is easy to spot.
    private static byte[] CreateContent(int seed, int size)
    {
        byte[] content = new byte[size];
        new Random(seed).NextBytes(content);
        return content;
    }

    private sealed record AttemptResult
    {
        public bool Succeeded { get; }

        public string? ExceptionType { get; }

        public AttemptResult(bool succeeded, string? exceptionType)
        {
            Succeeded = succeeded;
            ExceptionType = exceptionType;
        }
    }
}
