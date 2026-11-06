using System.Net.Http.Headers;

namespace AzurLaneModManager.ApiContract.Requests.Drafts;

/// <summary>
/// The bytes of one of the files a draft announced, streamed as the request's body.
/// The Api hashes what it receives and answers with a <see cref="AzurLaneModManager.Mods.Drafts.ModDraftFile"/>.
/// Sending the same file again replaces it, so a file that failed can be retried.
/// Only a draft takes files; a mod that is already committed answers 404.
/// </summary>
public sealed class UploadModDraftFileRequest : ApiRequest
{
    public const string Route = "/mods/{modId:guid}/draft/files/{**targetPath}";

    private readonly Stream _content;

    public Guid ModId { get; }

    /// <summary>
    /// The file's game path, one of the paths the draft announced.
    /// </summary>
    public string TargetPath { get; }

    public override HttpMethod Method => HttpMethod.Put;

    public override string Path => $"/mods/{ModId}/draft/files/{string.Join('/', TargetPath.Split('/').Select(Uri.EscapeDataString))}";

    public UploadModDraftFileRequest(Guid modId, string targetPath, Stream content)
    {
        ModId = modId;
        TargetPath = targetPath;
        _content = content;
    }

    protected override HttpContent? CreateContent()
    {
        StreamContent content = new(_content);
        content.Headers.ContentType = new MediaTypeHeaderValue("application/octet-stream");

        return content;
    }
}
