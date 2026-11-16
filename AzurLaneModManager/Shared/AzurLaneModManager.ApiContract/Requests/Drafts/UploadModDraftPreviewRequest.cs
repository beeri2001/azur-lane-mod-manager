using System.Net.Http.Headers;
using AzurLaneModManager.Mods.Directories;

namespace AzurLaneModManager.ApiContract.Requests.Drafts;

/// <summary>
/// The mod's preview image (PNG or JPEG), streamed as the request's body.
/// Only a draft that announced a preview accepts it.
/// It is not a game file: it has no game path and no hash, and the Api keeps it as
/// <see cref="ModDirectoryNames.PreviewFileName"/> with the right extension.
/// </summary>
public sealed class UploadModDraftPreviewRequest : ApiRequest
{
    public const string Route = "/mods/{modId:guid}/draft/preview";

    private readonly Stream _content;

    public Guid ModId { get; }

    public override HttpMethod Method => HttpMethod.Put;

    public override string Path => $"/mods/{ModId}/draft/preview";

    public UploadModDraftPreviewRequest(Guid modId, Stream content)
    {
        ModId = modId;
        _content = content;
    }

    protected override HttpContent? CreateContent()
    {
        StreamContent content = new(_content);
        content.Headers.ContentType = new MediaTypeHeaderValue("application/octet-stream");

        return content;
    }
}
