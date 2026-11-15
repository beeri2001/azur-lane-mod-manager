using System.Text.Json;
using AzurLaneModManager.ApiSearch.Discovery;
using AzurLaneModManager.Mods;
using AzurLaneModManager.Mods.Drafts;

namespace AzurLaneModManager.DesktopApp.ApiIntegration.Clients;

/// <summary>
/// Reads the names a mod cannot take on a mod server: those of its mods and of its drafts (the uploads that were started and not finished), which it refuses for another mod.
/// </summary>
public sealed class TakenNameReader
{
    private readonly ModCatalogClient _modCatalogClient;
    private readonly ModDraftClient _modDraftClient;

    public TakenNameReader(ModCatalogClient modCatalogClient, ModDraftClient modDraftClient)
    {
        _modCatalogClient = modCatalogClient;
        _modDraftClient = modDraftClient;
    }

    /// <summary>
    /// The names taken for the mod <paramref name="modId"/> on <paramref name="api"/>: those of every other mod and of every draft.
    /// </summary>
    /// <exception cref="HttpRequestException">The mod server could not be reached, or answered with an error.</exception>
    /// <exception cref="TaskCanceledException">The mod server did not answer in time, or <paramref name="cancellationToken"/> was cancelled.</exception>
    /// <exception cref="JsonException">An answer was not a list of mods or drafts.</exception>
    /// <exception cref="ModServerRefusedException">The mod server refused to list its drafts.</exception>
    public Task<IReadOnlyList<string>> ReadForModAsync(DiscoveredApi api, Guid modId, CancellationToken cancellationToken) =>
        ReadAsync(api, mod => mod.Id != modId, _ => true, cancellationToken);

    /// <summary>
    /// The names taken for new mods on <paramref name="api"/>: those of every mod and of every draft but <paramref name="ownDraftIds"/>, the drafts the new mods left
    ///  when their upload failed, as their uploads go on with them.
    /// </summary>
    /// <exception cref="HttpRequestException">The mod server could not be reached, or answered with an error.</exception>
    /// <exception cref="TaskCanceledException">The mod server did not answer in time, or <paramref name="cancellationToken"/> was cancelled.</exception>
    /// <exception cref="JsonException">An answer was not a list of mods or drafts.</exception>
    /// <exception cref="ModServerRefusedException">The mod server refused to list its drafts.</exception>
    public Task<IReadOnlyList<string>> ReadForNewModsAsync(DiscoveredApi api, IReadOnlySet<Guid> ownDraftIds, CancellationToken cancellationToken) =>
        ReadAsync(api, _ => true, draft => !ownDraftIds.Contains(draft.Id), cancellationToken);

    private async Task<IReadOnlyList<string>> ReadAsync(
        DiscoveredApi api,
        Func<Mod, bool> modTakesName,
        Func<ModDraft, bool> draftTakesName,
        CancellationToken cancellationToken)
    {
        IReadOnlyList<Mod> mods = await _modCatalogClient.GetModsAsync(api, cancellationToken);
        IReadOnlyList<ModDraft> drafts = await _modDraftClient.GetDraftsAsync(api, cancellationToken);

        IEnumerable<string> modNameQuery =
            from mod in mods
            where modTakesName(mod)
            select mod.Name;

        IEnumerable<string> draftNameQuery =
            from draft in drafts
            where draftTakesName(draft)
            select draft.Name;

        IEnumerable<string> takenNameQuery = modNameQuery.Concat(draftNameQuery);

        return takenNameQuery.ToList();
    }
}
