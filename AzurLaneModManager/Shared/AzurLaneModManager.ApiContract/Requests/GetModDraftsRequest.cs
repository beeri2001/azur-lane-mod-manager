namespace AzurLaneModManager.ApiContract.Requests;

/// <summary>
/// The drafts that were started and not committed yet, as a list of <see cref="Mods.ModDraft"/>, the one that was active
/// last first.
/// </summary>
public sealed class GetModDraftsRequest : ApiRequest
{
    public const string Route = StartModDraftRequest.Route;

    public override HttpMethod Method => HttpMethod.Get;

    public override string Path => Route;
}
