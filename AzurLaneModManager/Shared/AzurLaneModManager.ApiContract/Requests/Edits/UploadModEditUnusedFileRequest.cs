using System.Net.Http.Headers;

namespace AzurLaneModManager.ApiContract.Requests.Edits;

/// <summary>
/// The content of one of the unused files an edit announced as uploaded, streamed as the request's body.
/// The Api hashes what it receives and answers with a <see cref="AzurLaneModManager.Mods.Edits.ModEditUnusedFile"/>; sending the same file again replaces it. 404
///  when the mod is not being edited, 400 for a file the edit did not announce.
/// </summary>
public sealed class UploadModEditUnusedFileRequest : ApiRequest
{
    public const string Route = "/mods/{modId:guid}/edit/unused-files/{**path}";

    private readonly Stream _content;

    public Guid ModId { get; }

    /// <summary>
    /// The file's path inside the mod's directory, one of the paths the edit announced as uploaded.
    /// </summary>
    public string FilePath { get; }

    public override HttpMethod Method => HttpMethod.Put;

    public override string Path => $"/mods/{ModId}/edit/unused-files/{string.Join('/', FilePath.Split('/').Select(Uri.EscapeDataString))}";

    public UploadModEditUnusedFileRequest(Guid modId, string filePath, Stream content)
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
