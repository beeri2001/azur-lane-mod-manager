namespace AzurLaneModManager.ApiContract.StaleDirectories;

/// <summary>
/// What deleting the stale directories did: which were deleted, and which could not be (a file in use, for example).
/// </summary>
public class DeleteStaleDirectoriesResult
{
    public List<string> DeletedNames { get; set; } = [];

    public List<StaleDirectoryFailure> Failures { get; set; } = [];
}

/// <summary>
/// A stale directory that could not be deleted, and why.
/// </summary>
public class StaleDirectoryFailure
{
    public string Name { get; set; } = string.Empty;

    public string Reason { get; set; } = string.Empty;
}
