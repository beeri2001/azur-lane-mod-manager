using System.Net.Http.Headers;
using AzurLaneModManager.Mods.Directories;
using AzurLaneModManager.Mods;

namespace AzurLaneModManager.ApiContract.Requests.Drafts;

/// <summary>
/// The mod's card image (PNG or JPEG, see <see cref="Mod.HasCardImage"/>), streamed as the request's body.
/// Only a draft that announced a card image accepts it; the Api keeps it as <see cref="ModDirectoryNames.CardImageFileName"/> with the right extension.
/// </summary>
public sealed class UploadModDraftCardImageRequest : ApiRequest
{
    public const string Route = "/mods/{modId:guid}/draft/card-image";

    private readonly Stream _content;

    public Guid ModId { get; }

    public override HttpMethod Method => HttpMethod.Put;

    public override string Path => $"/mods/{ModId}/draft/card-image";

    public UploadModDraftCardImageRequest(Guid modId, Stream content)
    {
        ModId = modId;
        _content = content;
    }

    protected override HttpContent? CreateContent()
    {
        StreamContent content = new StreamContent(_content);
        content.Headers.ContentType = new MediaTypeHeaderValue("application/octet-stream");

        return content;
    }
}
