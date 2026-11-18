namespace AzurLaneModManager.DesktopApp.ApiIntegration.Updating;

/// <summary>
/// Reads the free space of the drive a path is on.
/// </summary>
public sealed class DriveFreeSpaceReader : IFreeSpaceReader
{
    public long? ReadFreeBytes(string path)
    {
        try
        {
            string? root = Path.GetPathRoot(Path.GetFullPath(path));

            return string.IsNullOrEmpty(root) ? null : new DriveInfo(root).AvailableFreeSpace;
        }
        catch (Exception exception) when (exception is ArgumentException or IOException or UnauthorizedAccessException)
        {
            return null;
        }
    }
}
