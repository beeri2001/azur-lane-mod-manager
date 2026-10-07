using System.Diagnostics;
using System.Text;
using AzurLaneModManager.Core.AzurLaneFiles;

namespace AzurLaneModManager.MobileApp.Prototyping;

/// <summary>
/// Reads a large file slowly, one small chunk at a time with a delay in between, so there is a wide window to
/// kill the Shizuku server from outside the app while the read is still in progress. Every earlier test killed
/// Shizuku between commands, where the app's own readiness check caught it before anything ran; this is for
/// killing it while a command is actually talking to Shizuku's pipe.
/// </summary>
public sealed class ShizukuKillMidReadDebugService
{
    private const int ChunkSize = 64 * 1024;

    private readonly IAzurLaneFileReader _reader;
    private readonly string _path;
    private readonly TimeSpan _delayPerChunk;

    /// <param name="reader">Reads the file; any reader/root works, this does not write anything.</param>
    /// <param name="path">A large file to read slowly.</param>
    /// <param name="delayPerChunk">Delay after each 64 KB chunk, to slow the read down enough to kill Shizuku mid-transfer.</param>
    public ShizukuKillMidReadDebugService(IAzurLaneFileReader reader, string path, TimeSpan delayPerChunk)
    {
        _reader = reader;
        _path = path;
        _delayPerChunk = delayPerChunk;
    }

    /// <summary>
    /// Runs the slow read and returns a text report: how many bytes were read before it stopped, how it stopped,
    /// and how long that took.
    /// </summary>
    public async Task<string> RunAsync()
    {
        StringBuilder report = new();
        report.Append("Slow read (for killing Shizuku mid-transfer):");
        report.AppendLine();
        report.Append($"path: {_path}");

        Stopwatch stopwatch = Stopwatch.StartNew();
        long bytesRead = 0;

        try
        {
            await using Stream stream = await _reader.OpenReadAsync(_path);
            byte[] buffer = new byte[ChunkSize];
            int readCount;
            while ((readCount = await stream.ReadAsync(buffer)) > 0)
            {
                bytesRead += readCount;
                await Task.Delay(_delayPerChunk);
            }

            report.AppendLine();
            report.Append($"OK finished, {bytesRead} bytes read in {stopwatch.ElapsedMilliseconds} ms (nothing interrupted it)");
        }
        catch (Exception exception)
        {
            Debug.WriteLine($"[{nameof(ShizukuKillMidReadDebugService)}] Stopped after {bytesRead} bytes: {exception}");
            report.AppendLine();
            report.Append($"STOPPED after {bytesRead} bytes, {stopwatch.ElapsedMilliseconds} ms: {exception.GetType().Name}: {exception.Message}");
        }

        return report.ToString();
    }
}
