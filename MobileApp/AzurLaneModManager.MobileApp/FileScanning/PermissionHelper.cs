namespace AzurLaneModManager.MobileApp.FileScanning;

/// <summary>
/// Status of directory access permission.
/// </summary>
public enum DirectoryAccessStatus
{
    /// <summary>Directory does not exist.</summary>
    NotFound,

    /// <summary>Directory exists and is accessible.</summary>
    Accessible,

    /// <summary>Directory exists but access is denied.</summary>
    PermissionDenied,

    /// <summary>An error occurred while checking access.</summary>
    Error
}

/// <summary>
/// Utility for checking and handling file system permissions.
/// </summary>
public static class PermissionHelper
{
    /// <summary>
    /// Check if a directory can be accessed.
    /// Attempts to read the directory to verify actual access, not just existence.
    /// </summary>
    public static bool CanAccessDirectory(string path)
    {
        try
        {
            var dir = new DirectoryInfo(path);
            if (!dir.Exists)
                return false;

            // Try to enumerate files - this will throw if we don't have permission
            _ = dir.GetFiles("*", SearchOption.TopDirectoryOnly);
            return true;
        }
        catch (UnauthorizedAccessException)
        {
            return false;
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"[PermissionHelper] Error checking access to {path}: {ex.Message}");
            return false;
        }
    }

    /// <summary>
    /// Get detailed permission status for a directory.
    /// </summary>
    public static DirectoryAccessStatus GetPermissionStatus(string path)
    {
        try
        {
            var dir = new DirectoryInfo(path);
            if (!dir.Exists)
                return DirectoryAccessStatus.NotFound;

            try
            {
                _ = dir.GetFiles("*", SearchOption.TopDirectoryOnly);
                return DirectoryAccessStatus.Accessible;
            }
            catch (UnauthorizedAccessException exception)
            {
                return DirectoryAccessStatus.PermissionDenied;
            }
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"[PermissionHelper] Error checking access to {path}: {ex.Message}");
            return DirectoryAccessStatus.Error;
        }
    }
}
