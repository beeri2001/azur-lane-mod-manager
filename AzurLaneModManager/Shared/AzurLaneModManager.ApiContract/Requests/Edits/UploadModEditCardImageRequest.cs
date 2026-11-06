using System.Net.Http.Headers;
using AzurLaneModManager.Mods;
using AzurLaneModManager.Mods.Edits;

namespace AzurLaneModManager.ApiContract.Requests.Edits;

/// <summary>
/// The new card image (PNG or JPEG) of a mod being edited, streamed as the request's body.
/// Only an edit that replaces the card image (<see cref="ModEditStart.CardImageChange"/> is <see cref="ModPreviewChange.Replace"/>) accepts it.
/// </summary>
public sealed class UploadModEditCardImageRequest : ApiRequest
{
    public const string Route = "/mods/{modId:guid}/edit/card-image";

    private readonly Stream _content;

    public Guid ModId { get; }

    public override HttpMethod Method => HttpMethod.Put;

    public override string Path => $"/mods/{ModId}/edit/card-image";

    public UploadModEditCardImageRequest(Guid modId, Stream content)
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
