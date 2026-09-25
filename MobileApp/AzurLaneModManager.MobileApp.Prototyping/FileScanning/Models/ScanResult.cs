namespace AzurLaneModManager.MobileApp.Prototyping.FileScanning.Models;

/// <summary>
/// Result of scanning a game's asset directory.
/// </summary>
public class ScanResult
{
    /// <summary>
    /// Whether the scan completed successfully.
    /// </summary>
    public bool Success { get; set; }

    /// <summary>
    /// List of asset bundles found during the scan.
    /// </summary>
    public List<BundleInfo> Bundles { get; set; } = new();

    /// <summary>
    /// Error message if the scan failed; otherwise null.
    /// </summary>
    public string? ErrorMessage { get; set; }
}
