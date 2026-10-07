using System.Diagnostics;
using System.Security.Cryptography;
using System.Text;
using AzurLaneModManager.Core.AzurLaneFiles;
using AzurLaneModManager.MobileApp.Prototyping.FileScanning;
using AzurLaneModManager.MobileApp.Prototyping.FileScanning.Models;
using AzurLaneModManager.MobileApp.ShizukuAccess.Connection;

namespace AzurLaneModManager.MobileApp.Prototyping;

/// <summary>
/// In-memory service that runs the game file scan and keeps its latest result, for showing and debugging.
/// The scan starts by itself whenever Shizuku becomes ready.
/// </summary>
public sealed class FileScanDebugService
{
    private readonly FileScanner _fileScanner;
    private readonly IAzurLaneFileReader _fileReader;
    private readonly ShizukuService _shizukuService;
    private int _isScanning;

    /// <summary>
    /// Scan results from the last scan operation.
    /// </summary>
    public ScanResult? LastScanResult { get; private set; }

    /// <summary>
    /// Timestamp of the last scan.
    /// </summary>
    public DateTime? LastScanTime { get; private set; }

    /// <summary>
    /// What reading one bundle of each type after the last scan looked like, one line per bundle type.
    /// </summary>
    public string? LastReadCheckReport { get; private set; }

    /// <summary>
    /// Whether a scan is running right now.
    /// </summary>
    public bool IsScanning => Volatile.Read(ref _isScanning) == 1;

    /// <summary>
    /// Raised when a scan starts and when it finishes.
    /// </summary>
    public event EventHandler? ScanStateChanged;

    public FileScanDebugService(FileScanner fileScanner, IAzurLaneFileReader fileReader, ShizukuService shizukuService)
    {
        _fileScanner = fileScanner;
        _fileReader = fileReader;
        _shizukuService = shizukuService;

        _shizukuService.StateChanged += OnShizukuStateChanged;
        StartScanIfReady();
    }

    /// <summary>
    /// Scan the Azur Lane EN/Global client's game data and store the result.
    /// Does nothing when a scan is already running.
    /// </summary>
    public async Task ScanGameAsync()
    {
        if (Interlocked.CompareExchange(ref _isScanning, 1, 0) != 0)
            return;

        ScanStateChanged?.Invoke(this, EventArgs.Empty);

        try
        {
            ScanResult result = await _fileScanner.ScanGameDataAsync();
            LastScanResult = result;
            LastScanTime = DateTime.Now;

            System.Diagnostics.Debug.WriteLine($"[{nameof(FileScanDebugService)}] Scan finished: success {result.Success}, {result.Bundles.Count} bundles");
            if (!result.Success)
                System.Diagnostics.Debug.WriteLine($"[{nameof(FileScanDebugService)}] Error: {result.ErrorMessage}");

            LastReadCheckReport = result.Success ? await ReadOneBundlePerTypeAsync(result) : null;
        }
        catch (Exception exception)
        {
            System.Diagnostics.Debug.WriteLine($"[{nameof(FileScanDebugService)}] Exception: {exception}");
            LastScanResult = new ScanResult
            {
                Success = false,
                ErrorMessage = $"Scan failed with exception: {exception.Message}"
            };
            LastScanTime = DateTime.Now;
        }
        finally
        {
            Volatile.Write(ref _isScanning, 0);
            ScanStateChanged?.Invoke(this, EventArgs.Empty);
        }
    }

    /// <summary>
    /// A short text describing the latest scan, for showing on screen.
    /// </summary>
    public string GetSummary()
    {
        if (IsScanning)
            return "Scanning the game files...";

        if (LastScanResult is null || LastScanTime is null)
            return "No scan has run yet.";

        string scanTime = LastScanTime.Value.ToString("HH:mm:ss");
        if (!LastScanResult.Success)
            return $"Scan failed at {scanTime}:\n{LastScanResult.ErrorMessage}";

        StringBuilder summary = new();
        summary.AppendLine($"Scan finished at {scanTime}");

        IEnumerable<IGrouping<BundleType, BundleInfo>> groups =
            from bundle in LastScanResult.Bundles
            group bundle by bundle.Type into typeGroup
            orderby typeGroup.Key
            select typeGroup;

        foreach (IGrouping<BundleType, BundleInfo> group in groups)
        {
            long groupSize = group.Sum(bundle => bundle.FileSize);
            summary.AppendLine($"{group.Key}: {group.Count()} bundles, {FormatSize(groupSize)}");
        }

        long totalSize = LastScanResult.Bundles.Sum(bundle => bundle.FileSize);
        summary.Append($"Total: {LastScanResult.Bundles.Count} bundles, {FormatSize(totalSize)}");

        if (LastReadCheckReport is not null)
        {
            summary.AppendLine();
            summary.AppendLine();
            summary.Append(LastReadCheckReport);
        }

        return summary.ToString();
    }

    private void OnShizukuStateChanged(object? sender, EventArgs eventArgs)
    {
        StartScanIfReady();
    }

    private void StartScanIfReady()
    {
        if (_shizukuService.State == ShizukuState.Ready)
            Task.Run(ScanGameAsync);
    }

    // Reads the median-sized bundle of every type completely, to prove that file contents come through intact.
    private async Task<string> ReadOneBundlePerTypeAsync(ScanResult result)
    {
        StringBuilder report = new();
        report.Append("Read check (SHA-256 of one bundle per type):");

        IEnumerable<IGrouping<BundleType, BundleInfo>> groups =
            from bundle in result.Bundles
            group bundle by bundle.Type into typeGroup
            orderby typeGroup.Key
            select typeGroup;

        foreach (IGrouping<BundleType, BundleInfo> group in groups)
        {
            List<BundleInfo> bundlesBySize = group.OrderBy(bundle => bundle.FileSize).ToList();
            BundleInfo bundle = bundlesBySize[bundlesBySize.Count / 2];

            report.AppendLine();
            report.Append(await ReadBundleAsync(bundle));
        }

        return report.ToString();
    }

    private async Task<string> ReadBundleAsync(BundleInfo bundle)
    {
        Stopwatch stopwatch = Stopwatch.StartNew();

        try
        {
            using IncrementalHash hash = IncrementalHash.CreateHash(HashAlgorithmName.SHA256);
            long bytesRead = 0;

            await using (Stream content = await _fileReader.OpenReadAsync(bundle.Path))
            {
                byte[] buffer = new byte[81920];
                int readCount;
                while ((readCount = await content.ReadAsync(buffer)) > 0)
                {
                    hash.AppendData(buffer, 0, readCount);
                    bytesRead += readCount;
                }
            }

            string sha256 = Convert.ToHexString(hash.GetHashAndReset()).ToLowerInvariant();
            string sizeCheck = bytesRead == bundle.FileSize ? "size ok" : $"SIZE MISMATCH (expected {bundle.FileSize})";

            Debug.WriteLine($"[{nameof(FileScanDebugService)}] Read {bundle.Path}: {bytesRead} bytes, sha256 {sha256}, {stopwatch.ElapsedMilliseconds} ms");
            return $"{bundle.Type}: {bundle.Name}, {FormatSize(bytesRead)} ({sizeCheck}), {sha256[..12]}, {stopwatch.ElapsedMilliseconds} ms";
        }
        catch (Exception exception)
        {
            Debug.WriteLine($"[{nameof(FileScanDebugService)}] Read of {bundle.Path} failed: {exception}");
            return $"{bundle.Type}: {bundle.Name}, read FAILED: {exception.Message}";
        }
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
