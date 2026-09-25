using AzurLaneModManager.Core.AzurLaneFiles;
using AzurLaneModManager.Core.AzurLaneFiles.Exceptions;
using AzurLaneModManager.MobileApp.Prototyping.FileScanning.Models;

namespace AzurLaneModManager.MobileApp.Prototyping.FileScanning;

/// <summary>
/// Orchestrates the scanning of Azur Lane asset bundles across multiple bundle types.
/// Uses an IAzurLaneFileReader to reach the game files and BundleFileScanner to find individual bundles.
/// </summary>
public class FileScanner
{
    // Each of these directories holds its bundles directly (no subdirectories).
    private static readonly IReadOnlyDictionary<BundleType, string> DirectoryNamesByBundleType = new Dictionary<BundleType, string>
    {
        { BundleType.Live2d, FileScanningConstants.BundleDirectories.Live2d },
        { BundleType.Painting, FileScanningConstants.BundleDirectories.Painting },
        { BundleType.SpinePainting, FileScanningConstants.BundleDirectories.SpinePainting },
        { BundleType.ShipyardIcon, FileScanningConstants.BundleDirectories.ShipyardIcon }
    };

    private readonly IAzurLaneFileReader _fileReader;

    public FileScanner(IAzurLaneFileReader fileReader)
    {
        _fileReader = fileReader;
    }

    /// <summary>
    /// Scan the EN/Global client's AssetBundles directory for asset bundle files.
    /// Every problem reaching the files is returned as a failed result with a message.
    /// </summary>
    public async Task<ScanResult> ScanGameDataAsync(CancellationToken cancellationToken = default)
    {
        try
        {
            bool assetBundlesExist = await _fileReader.DirectoryExistsAsync(FileScanningConstants.AssetBundlesPath, cancellationToken);
            if (!assetBundlesExist)
            {
                var errorMessage = $"Game data directory not found for {FileScanningConstants.GamePackageName}.\n\n" +
                    $"Checked path:\n{FileScanningConstants.AssetBundlesPath}\n\n" +
                    $"Please ensure:\n" +
                    $"• The game is installed and has been launched at least once\n" +
                    $"• Shizuku is running and this app is allowed to use it\n" +
                    $"• Game resources have been downloaded";

                return new ScanResult { Success = false, ErrorMessage = errorMessage };
            }

            var allBundles = new List<BundleInfo>();

            foreach ((BundleType bundleType, string directoryName) in DirectoryNamesByBundleType)
            {
                string directoryPath = $"{FileScanningConstants.AssetBundlesPath}/{directoryName}";
                allBundles.AddRange(await BundleFileScanner.ScanDirectoryAsync(_fileReader, directoryPath, bundleType, cancellationToken));
            }

            if (allBundles.Count == 0)
            {
                return new ScanResult
                {
                    Success = false,
                    ErrorMessage = $"No bundle files found in {FileScanningConstants.AssetBundlesPath}"
                };
            }

            return new ScanResult { Success = true, Bundles = allBundles };
        }
        catch (AzurLaneFileAccessException exception)
        {
            return new ScanResult { Success = false, ErrorMessage = exception.Message };
        }
    }
}
