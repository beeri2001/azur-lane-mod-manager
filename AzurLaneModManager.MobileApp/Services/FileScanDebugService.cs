using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using AzurLaneModManager.MobileApp.FileScanning;
using AzurLaneModManager.MobileApp.FileScanning.Models;

namespace AzurLaneModManager.MobileApp.Services;

/// <summary>
/// In-memory service for managing file scan results.
/// Used for debugging and testing the file scanning functionality.
/// </summary>
public static class FileScanDebugService
{
    /// <summary>
    /// Scan results from the last scan operation.
    /// </summary>
    public static ScanResult? LastScanResult { get; private set; }

    /// <summary>
    /// Timestamp of the last scan.
    /// </summary>
    public static DateTime? LastScanTime { get; private set; }

    /// <summary>
    /// The game version that was scanned.
    /// </summary>
    public static string? ScannedGameVersion { get; private set; }

    /// <summary>
    /// Initiate a scan of the first detected game version.
    /// Results are stored in memory for debugging purposes.
    /// </summary>
    public static async Task ScanFirstDetectedGameAsync()
    {
        try
        {
            // Detect installed game versions
            var installedVersions = await FileScanner.DetectInstalledGameVersionsAsync();

            if (installedVersions.Count == 0)
            {
                LastScanResult = new ScanResult
                {
                    Success = false,
                    ErrorMessage = "No Azur Lane game versions detected on device."
                };
                LastScanTime = DateTime.Now;
                ScannedGameVersion = null;
                return;
            }

            // Scan the first detected version
            var firstVersion = installedVersions[0];
            ScannedGameVersion = firstVersion;
            LastScanTime = DateTime.Now;

            var result = await FileScanner.ScanGameDataAsync(firstVersion);
            LastScanResult = result;

            System.Diagnostics.Debug.WriteLine($"[FileScanDebugService] Scan completed at {LastScanTime}");
            System.Diagnostics.Debug.WriteLine($"[FileScanDebugService] Game: {firstVersion}");
            System.Diagnostics.Debug.WriteLine($"[FileScanDebugService] Success: {result.Success}");
            System.Diagnostics.Debug.WriteLine($"[FileScanDebugService] Bundles found: {result.Bundles.Count}");

            if (!result.Success && !string.IsNullOrEmpty(result.ErrorMessage))
            {
                System.Diagnostics.Debug.WriteLine($"[FileScanDebugService] Error: {result.ErrorMessage}");
            }
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"[FileScanDebugService] Exception: {ex.Message}");
            LastScanResult = new ScanResult
            {
                Success = false,
                ErrorMessage = $"Scan failed with exception: {ex.Message}"
            };
            LastScanTime = DateTime.Now;
        }
    }
}
