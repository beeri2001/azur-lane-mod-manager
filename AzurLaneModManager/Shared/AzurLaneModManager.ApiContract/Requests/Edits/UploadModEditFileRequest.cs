using System.Net.Http.Headers;

namespace AzurLaneModManager.ApiContract.Requests.Edits;

/// <summary>
/// The new content of one of the files an edit announced, streamed as the request's body.
/// The Api hashes what it receives and answers with a <see cref="AzurLaneModManager.Mods.Edits.ModEditFile"/>; sending the same file again replaces it. 404 when
///  the mod is not being edited, 400 for a file the edit did not announce.
/// </summary>
public sealed class UploadModEditFileRequest : ApiRequest
{
    public const string Route = "/mods/{modId:guid}/edit/files/{**targetPath}";

    private readonly Stream _content;

    public Guid ModId { get; }

    /// <summary>
    /// The file's game path, one of the paths the edit announced as uploaded.
    /// </summary>
    public string TargetPath { get; }

    public override HttpMethod Method => HttpMethod.Put;

    public override string Path => $"/mods/{ModId}/edit/files/{string.Join('/', TargetPath.Split('/').Select(Uri.EscapeDataString))}";

    public UploadModEditFileRequest(Guid modId, string targetPath, Stream content)
    {
        ModId = modId;
        TargetPath = targetPath;
        _content = content;
    }

    protected override HttpContent? CreateContent()
    {
        StreamContent content = new StreamContent(_content);
        content.Headers.ContentType = new MediaTypeHeaderValue("application/octet-stream");

        return content;
    }
}
