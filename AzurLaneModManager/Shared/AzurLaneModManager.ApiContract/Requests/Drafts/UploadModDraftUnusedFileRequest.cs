using System.Net.Http.Headers;

namespace AzurLaneModManager.ApiContract.Requests.Drafts;

/// <summary>
/// The bytes of one of the unused files a draft announced, streamed as the request's body. The Api hashes what it
/// receives and answers with a <see cref="AzurLaneModManager.Mods.Drafts.ModDraftUnusedFile"/>. Sending the same file
/// again replaces it, so a file that failed can be retried. Only a draft takes files; a mod that is already committed
/// answers 404.
/// </summary>
public sealed class UploadModDraftUnusedFileRequest : ApiRequest
{
    public const string Route = "/mods/{modId:guid}/draft/unused-files/{**path}";

    private readonly Stream _content;

    public Guid ModId { get; }

    /// <summary>
    /// The file's path inside the mod's directory, one of the paths the draft announced.
    /// </summary>
    public string FilePath { get; }

    public override HttpMethod Method => HttpMethod.Put;

    public override string Path => $"/mods/{ModId}/draft/unused-files/{string.Join('/', FilePath.Split('/').Select(Uri.EscapeDataString))}";

    public UploadModDraftUnusedFileRequest(Guid modId, string filePath, Stream content)
    {
        ModId = modId;
        FilePath = filePath;
        _content = content;
    }

    protected override HttpContent? CreateContent()
    {
        StreamContent content = new StreamContent(_content);
        content.Headers.ContentType = new MediaTypeHeaderValue("application/octet-stream");

        return content;
    }
}
