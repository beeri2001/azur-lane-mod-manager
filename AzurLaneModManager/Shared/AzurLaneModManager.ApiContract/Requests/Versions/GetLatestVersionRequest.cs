namespace AzurLaneModManager.ApiContract.Requests.Versions;

/// <summary>
/// Asks the Api for the suite's latest release (<see cref="Updates.LatestVersion"/>), and how the build with
/// <see cref="Commit"/> compares with it. The Api is the only part that asks GitHub, and it keeps the answer for a while.
/// This route stays the same in every version, so an app can ask an Api of another version too.
/// </summary>
public sealed class GetLatestVersionRequest : ApiRequest
{
    public const string Route = "/latest-version";
    public const string CommitParameter = "commit";

    /// <summary>
    /// The build commit of the asking app (<see cref="AppBuild.Commit"/>), or null to ask only for the release and the
    /// Api's own build.
    /// </summary>
    public string? Commit { get; }

    public override HttpMethod Method => HttpMethod.Get;

    public override string Path => Commit is null ? Route : $"{Route}?{CommitParameter}={Uri.EscapeDataString(Commit)}";

    public GetLatestVersionRequest(string? commit)
    {
        Commit = commit;
    }
}
