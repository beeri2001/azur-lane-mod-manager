namespace AzurLaneModManager.ApiContract;

/// <summary>
/// The Api's answer to a <see cref="Requests.Versions.GetVersionRequest"/>: the commit it was built from.
/// </summary>
public sealed class ApiVersion
{
    /// <summary>
    /// <see cref="AppBuild.Commit"/> of the Api's build; null when the build does not know it.
    /// </summary>
    public string? BuildCommit { get; set; }
}
