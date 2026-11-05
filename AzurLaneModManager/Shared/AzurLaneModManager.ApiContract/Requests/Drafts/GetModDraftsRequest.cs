namespace AzurLaneModManager.ApiContract.Requests.Drafts;

/// <summary>
/// The drafts that were started and not committed yet, as a list of
/// <see cref="AzurLaneModManager.Mods.Drafts.ModDraft"/>, the one that was active last first.
/// </summary>
public sealed class GetModDraftsRequest : ApiRequest
{
    public const string Route = "/mods/drafts";

    public override HttpMethod Method => HttpMethod.Get;

    public override string Path => Route;
}
