namespace AzurLaneModManager.MobileApp.Prototyping.FileScanning.Models;

/// <summary>
/// Represents an individual asset bundle file.
/// A complete skin is a combination of multiple bundles of different types.
/// </summary>
public class BundleInfo
{
    /// <summary>
    /// Unique identifier for this bundle (format: "type:filename").
    /// </summary>
    public string Id { get; set; } = string.Empty;

    /// <summary>
    /// Display name of the bundle (filename without extension).
    /// </summary>
    public string Name { get; set; } = string.Empty;

    /// <summary>
    /// Full file path to the bundle asset.
    /// </summary>
    public string Path { get; set; } = string.Empty;

    /// <summary>
    /// Type of bundle asset.
    /// </summary>
    public BundleType Type { get; set; }

    /// <summary>
    /// Size of the file in bytes.
    /// </summary>
    public long FileSize { get; set; }
}
