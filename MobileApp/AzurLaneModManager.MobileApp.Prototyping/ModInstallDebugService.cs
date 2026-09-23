using System.Diagnostics;
using System.Security.Cryptography;
using System.Text;
using AzurLaneModManager.Core.AzurLaneFiles;

namespace AzurLaneModManager.MobileApp.Prototyping;

/// <summary>
/// First real-data test of the writer: takes one bundle from the user's mod library and writes it over the
/// matching bundle in the game's own AssetBundles, through the same writer a real install would use. Reports
/// the source, the target before, and the target after, so the report itself shows whether the write happened.
/// Does not back up or restore the original; that is done outside the app before and after this test.
/// </summary>
public sealed class ModInstallDebugService
{
    private readonly IAzurLaneFileReader _modReader;
    private readonly IAzurLaneFileReader _gameReader;
    private readonly IAzurLaneFileWriter _gameWriter;
    private readonly string _sourcePath;
    private readonly string _targetPath;

    /// <param name="modReader">Reads from the mod library; rooted at the mod library's own directory, not the game's.</param>
    /// <param name="gameReader">Reads from the game's files, for the before/after checks on the target.</param>
    /// <param name="gameWriter">Writes to the game's files.</param>
    /// <param name="sourcePath">The mod bundle to install.</param>
    /// <param name="targetPath">The matching bundle path inside the game's AssetBundles.</param>
    public ModInstallDebugService(IAzurLaneFileReader modReader, IAzurLaneFileReader gameReader, IAzurLaneFileWriter gameWriter, string sourcePath, string targetPath)
    {
        _modReader = modReader;
        _gameReader = gameReader;
        _gameWriter = gameWriter;
        _sourcePath = sourcePath;
        _targetPath = targetPath;
    }

    /// <summary>
    /// Runs the test and returns a text report.
    /// </summary>
    public async Task<string> RunAsync()
    {
        StringBuilder report = new();
        report.Append("Mod install test:");
        report.AppendLine();
        report.Append($"source: {_sourcePath}");
        report.AppendLine();
        report.Append($"target: {_targetPath}");

        try
        {
            (string sourceHash, long sourceLength) = await CaptureAsync(_modReader, _sourcePath);
            report.AppendLine();
            report.Append($"source: {FormatSize(sourceLength)}, sha256 {sourceHash[..12]}");

            (string Hash, long Length)? original = await TryCaptureAsync(_gameReader, _targetPath);
            report.AppendLine();
            report.Append(original is { } capturedOriginal
                ? $"target before: {FormatSize(capturedOriginal.Length)}, sha256 {capturedOriginal.Hash[..12]}"
                : "target before: does not exist");

            Stopwatch stopwatch = Stopwatch.StartNew();
            await using (Stream sourceStream = await _modReader.OpenReadAsync(_sourcePath))
                await _gameWriter.WriteAsync(_targetPath, sourceStream);
            report.AppendLine();
            report.Append($"OK wrote the mod bundle over the target ({stopwatch.ElapsedMilliseconds} ms)");

            (string newHash, long newLength) = await CaptureAsync(_gameReader, _targetPath);
            report.AppendLine();
            report.Append($"target after: {FormatSize(newLength)}, sha256 {newHash[..12]}");

            report.AppendLine();
            report.Append(newHash == sourceHash
                ? "OK the target now matches the mod bundle"
                : "FAILED the target does not match the mod bundle");
        }
        catch (Exception exception)
        {
            Debug.WriteLine($"[{nameof(ModInstallDebugService)}] Failed: {exception}");
            report.AppendLine();
            report.Append($"FAILED: {exception.Message}");
        }

        return report.ToString();
    }

    /// <summary>
    /// Deletes the target bundle through the writer and reports whether it existed before, and whether it is
    /// gone afterwards (from this app's own reader; whether the game notices or replaces it is for the user
    /// to check in-game).
    /// </summary>
    public async Task<string> DeleteTargetAsync()
    {
        StringBuilder report = new();
        report.Append("Delete target bundle:");
        report.AppendLine();
        report.Append($"target: {_targetPath}");

        try
        {
            bool existedBefore = await _gameReader.ExistsAsync(_targetPath);
            report.AppendLine();
            report.Append(existedBefore ? "target exists before delete" : "target does not exist before delete, nothing to do");

            if (existedBefore)
            {
                await _gameWriter.DeleteAsync(_targetPath);
                report.AppendLine();
                report.Append("OK deleted");

                bool existsAfter = await _gameReader.ExistsAsync(_targetPath);
                report.AppendLine();
                report.Append(existsAfter ? "FAILED the target still exists after delete" : "OK the target no longer exists");
            }
        }
        catch (Exception exception)
        {
            Debug.WriteLine($"[{nameof(ModInstallDebugService)}] Delete failed: {exception}");
            report.AppendLine();
            report.Append($"FAILED: {exception.Message}");
        }

        return report.ToString();
    }

    private static async Task<(string Hash, long Length)?> TryCaptureAsync(IAzurLaneFileReader reader, string path)
    {
        if (!await reader.ExistsAsync(path))
            return null;

        return await CaptureAsync(reader, path);
    }

    private static async Task<(string Hash, long Length)> CaptureAsync(IAzurLaneFileReader reader, string path)
    {
        int lastSeparator = path.LastIndexOf('/');
        string directoryPath = path[..lastSeparator];
        string fileName = path[(lastSeparator + 1)..];

        IReadOnlyList<AzurLaneFileEntry> entries = await reader.ListAsync(directoryPath);
        AzurLaneFileEntry entry = entries.FirstOrDefault(candidate => candidate.Name == fileName)
            ?? throw new InvalidOperationException($"{path} was not found in the listing of {directoryPath}");

        byte[] hash;
        await using (Stream stream = await reader.OpenReadAsync(path))
            hash = await SHA256.HashDataAsync(stream);

        return (Convert.ToHexString(hash).ToLowerInvariant(), entry.Length);
    }

    private static string FormatSize(long sizeInBytes)
    {
        string[] units = ["B", "KB", "MB", "GB"];
        double size = sizeInBytes;
        int unitIndex = 0;

        while (size >= 1024 && unitIndex < units.Length - 1)
        {
            size /= 1024;
            unitIndex++;
        }

        return $"{size:0.#} {units[unitIndex]}";
    }
}
