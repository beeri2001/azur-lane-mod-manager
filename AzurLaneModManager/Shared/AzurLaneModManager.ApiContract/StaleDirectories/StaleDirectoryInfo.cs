namespace AzurLaneModManager.ApiContract.StaleDirectories;

/// <summary>
/// A stale directory in the Api's mod library, as the Api reports it: no mod points to it and nothing has written to it for a while, so it is what an interrupted
///  import or remove left behind.
/// </summary>
public class StaleDirectoryInfo
{
    public string Name { get; set; } = string.Empty;

    public int FileCount { get; set; }

    public long TotalBytes { get; set; }
}
