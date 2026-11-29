namespace AzurLaneModManager.DesktopApp.ApiIntegration.Updating;

/// <summary>
/// Reads how much room is left on a disk.
/// </summary>
public interface IFreeSpaceReader
{
    /// <summary>
    /// The bytes free on the disk that holds <paramref name="path"/>, or null when that cannot be read.
    /// </summary>
    long? ReadFreeBytes(string path);
}
