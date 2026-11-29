namespace AzurLaneModManager.ApiContract.Requests.Versions;

/// <summary>
/// Asks the Api for a file of the release <see cref="GetLatestVersionRequest"/> names, by its kind (<see cref="Updates.ReleaseFileKinds"/>).
/// The Api answers with the file and its digest as the ETag, and a part of it for a range request, so a download can be resumed; a range request with an If-Range of
///  another release's digest gets the whole file.
/// While the file is not ready the Api answers 503 Service Unavailable with its <see cref="Updates.ReleaseFileStatus"/> (and starts downloading it), and 404 Not Found when
///  the release has no file of that kind.
/// This route stays the same in every version, so an app can ask an Api of another version too.
/// </summary>
public sealed class GetReleaseFileRequest : ApiRequest
{
    public const string Route = "/release-files/{kind}";

    public string Kind { get; }

    public override HttpMethod Method => HttpMethod.Get;

    public override string Path => $"/release-files/{Uri.EscapeDataString(Kind)}";

    public GetReleaseFileRequest(string kind)
    {
        Kind = kind;
    }
}
