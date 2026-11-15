using System.Net.Http.Json;
using System.Text.Json;
using AzurLaneModManager.ApiContract;
using AzurLaneModManager.ApiContract.Requests.Drafts;
using AzurLaneModManager.ApiContract.Requests.Mods;
using AzurLaneModManager.ApiSearch.Discovery;
using AzurLaneModManager.Mods;
using AzurLaneModManager.Mods.Drafts;

namespace AzurLaneModManager.DesktopApp.ApiIntegration.Clients;

/// <summary>
/// Uploads mods to the mod server in steps, as drafts: start a draft with a mod's metadata (or change a draft's), send its files and its preview, then commit it,
///  which adds the mod to the catalog; or cancel it.
/// Also lists the drafts that were never committed.
/// Its steps match those of <see cref="ModEditClient"/>.
/// </summary>
public sealed class ModDraftClient
{
    private readonly ApiRequestSender _sender;
    private readonly JsonSerializerOptions _jsonOptions = ApiJson.CreateOptions();

    public ModDraftClient(ApiRequestSender sender)
    {
        _sender = sender;
    }

    /// <summary>
    /// Start a draft of a mod on <paramref name="api"/> with <paramref name="modId"/>, a new id the mod keeps once committed.
    /// Knowing the id beforehand, the caller can cancel the draft also when the answer never arrived.
    /// Sending the same start again leaves the draft as it is.
    /// </summary>
    /// <exception cref="ModServerRefusedException">
    /// <see cref="ModServerRefusal.Conflict"/>: a mod with that name exists or is being drafted, or the id is taken; <see cref="ModServerRefusal.Invalid"/>: the
    ///  metadata or a file path is not valid.
    /// </exception>
    /// <exception cref="HttpRequestException">The mod server could not be reached, or failed otherwise.</exception>
    /// <exception cref="TaskCanceledException">The mod server did not answer in time, or the step was cancelled.</exception>
    public async Task StartAsync(DiscoveredApi api, Guid modId, ModDraftStart start, CancellationToken cancellationToken)
    {
        using HttpResponseMessage response = await _sender.SendAsync(api, new StartModDraftRequest(modId, start), cancellationToken);
    }

    /// <summary>
    /// Change the details of a draft that started already to <paramref name="start"/>, so an upload can go on with it after the mod changed: what arrived for a file
    ///  still announced stays, and what is no longer announced goes.
    /// </summary>
    /// <exception cref="ModServerRefusedException">
    /// <see cref="ModServerRefusal.Conflict"/>: a mod with the new name exists or is being drafted, or the draft is busy; <see cref="ModServerRefusal.Invalid"/>: the
    ///  metadata or a file path is not valid;
    /// <see cref="ModServerRefusal.NotFound"/>: there is no such draft.
    /// </exception>
    /// <exception cref="HttpRequestException">The mod server could not be reached, or failed otherwise.</exception>
    /// <exception cref="TaskCanceledException">The mod server did not answer in time, or the step was cancelled.</exception>
    public async Task UpdateAsync(DiscoveredApi api, Guid modId, ModDraftStart start, CancellationToken cancellationToken)
    {
        using HttpResponseMessage response = await _sender.SendAsync(api, new UpdateModDraftRequest(modId, start), cancellationToken);
    }

    /// <summary>
    /// Send one of the files the draft announced, at its game path <paramref name="targetPath"/>.
    /// Sending a file again replaces it.
    /// Returns what the mod server stored, with the hash of what it received.
    /// </summary>
    /// <exception cref="ModServerRefusedException">
    /// <see cref="ModServerRefusal.Invalid"/>: the draft did not announce the file;
    /// <see cref="ModServerRefusal.Conflict"/>: the draft is being committed;
    /// <see cref="ModServerRefusal.NotFound"/>: there is no such draft.
    /// </exception>
    /// <exception cref="HttpRequestException">The mod server could not be reached, or failed otherwise.</exception>
    /// <exception cref="TaskCanceledException">The mod server did not answer in time, or the step was cancelled.</exception>
    /// <exception cref="JsonException">The answer was not a draft's file.</exception>
    public async Task<ModDraftFile> UploadFileAsync(DiscoveredApi api, Guid modId, string targetPath, Stream content, CancellationToken cancellationToken)
    {
        using HttpResponseMessage response = await _sender.SendAsync(api, new UploadModDraftFileRequest(modId, targetPath, content), cancellationToken);

        return await response.Content.ReadFromJsonAsync<ModDraftFile>(_jsonOptions, cancellationToken)
            ?? throw new JsonException("The answer held no file.");
    }

    /// <summary>
    /// Send one of the unused files the draft announced, at its path <paramref name="path"/> inside the mod's directory.
    /// Sending a file again replaces it.
    /// Returns what the mod server stored, with the hash of what it received.
    /// </summary>
    /// <exception cref="ModServerRefusedException">
    /// <see cref="ModServerRefusal.Invalid"/>: the draft did not announce the file;
    /// <see cref="ModServerRefusal.Conflict"/>: the draft is being committed;
    /// <see cref="ModServerRefusal.NotFound"/>: there is no such draft.
    /// </exception>
    /// <exception cref="HttpRequestException">The mod server could not be reached, or failed otherwise.</exception>
    /// <exception cref="TaskCanceledException">The mod server did not answer in time, or the step was cancelled.</exception>
    /// <exception cref="JsonException">The answer was not a draft's unused file.</exception>
    public async Task<ModDraftUnusedFile> UploadUnusedFileAsync(DiscoveredApi api, Guid modId, string path, Stream content, CancellationToken cancellationToken)
    {
        using HttpResponseMessage response = await _sender.SendAsync(api, new UploadModDraftUnusedFileRequest(modId, path, content), cancellationToken);

        return await response.Content.ReadFromJsonAsync<ModDraftUnusedFile>(_jsonOptions, cancellationToken)
            ?? throw new JsonException("The answer held no unused file.");
    }

    /// <summary>
    /// Send the preview image the draft announced.
    /// </summary>
    /// <exception cref="ModServerRefusedException">
    /// <see cref="ModServerRefusal.Invalid"/>: the draft did not announce a preview, or it is not an image the mod server takes;
    ///  <see cref="ModServerRefusal.Conflict"/>: the draft is being committed;
    /// <see cref="ModServerRefusal.NotFound"/>: there is no such draft.
    /// </exception>
    /// <exception cref="HttpRequestException">The mod server could not be reached, or failed otherwise.</exception>
    /// <exception cref="TaskCanceledException">The mod server did not answer in time, or the step was cancelled.</exception>
    public async Task UploadPreviewAsync(DiscoveredApi api, Guid modId, Stream content, CancellationToken cancellationToken)
    {
        using HttpResponseMessage response = await _sender.SendAsync(api, new UploadModDraftPreviewRequest(modId, content), cancellationToken);
    }

    /// <summary>
    /// Send the card image the draft announced.
    /// </summary>
    /// <exception cref="ModServerRefusedException">
    /// <see cref="ModServerRefusal.Invalid"/>: the draft did not announce a card image, or it is not an image the mod server takes;
    ///  <see cref="ModServerRefusal.Conflict"/>: the draft is being committed;
    /// <see cref="ModServerRefusal.NotFound"/>: there is no such draft.
    /// </exception>
    /// <exception cref="HttpRequestException">The mod server could not be reached, or failed otherwise.</exception>
    /// <exception cref="TaskCanceledException">The mod server did not answer in time, or the step was cancelled.</exception>
    public async Task UploadCardImageAsync(DiscoveredApi api, Guid modId, Stream content, CancellationToken cancellationToken)
    {
        using HttpResponseMessage response = await _sender.SendAsync(api, new UploadModDraftCardImageRequest(modId, content), cancellationToken);
    }

    /// <summary>
    /// Finish a draft whose files and preview have all arrived: the mod server adds the mod to its catalog.
    /// Returns the new mod.
    /// </summary>
    /// <exception cref="ModServerRefusedException">
    /// <see cref="ModServerRefusal.Conflict"/>: something announced has not arrived, a mod with that name was added in the meantime, or the draft is busy;
    ///  <see cref="ModServerRefusal.NotFound"/>: there is no such draft.
    /// </exception>
    /// <exception cref="HttpRequestException">The mod server could not be reached, or failed otherwise.</exception>
    /// <exception cref="TaskCanceledException">The mod server did not answer in time, or the step was cancelled.</exception>
    /// <exception cref="JsonException">The answer was not a mod.</exception>
    public async Task<Mod> CommitAsync(DiscoveredApi api, Guid modId, CancellationToken cancellationToken)
    {
        using HttpResponseMessage response = await _sender.SendAsync(api, new CommitModDraftRequest(modId), cancellationToken);

        return await response.Content.ReadFromJsonAsync<Mod>(_jsonOptions, cancellationToken)
            ?? throw new JsonException("The answer held no mod.");
    }

    /// <summary>
    /// Whether the draft with <paramref name="modId"/> was committed: the catalog has a mod with its id.
    /// </summary>
    /// <exception cref="HttpRequestException">The mod server could not be reached, or failed otherwise.</exception>
    /// <exception cref="TaskCanceledException">The mod server did not answer in time, or the step was cancelled.</exception>
    public async Task<bool> IsCommittedAsync(DiscoveredApi api, Guid modId, CancellationToken cancellationToken)
    {
        try
        {
            using HttpResponseMessage response = await _sender.SendAsync(api, new GetModRequest(modId), cancellationToken);

            return true;
        }
        catch (ModServerRefusedException exception) when (exception.Refusal == ModServerRefusal.NotFound)
        {
            return false;
        }
    }

    /// <summary>
    /// Give up a draft: the mod server forgets it and deletes what it received.
    /// </summary>
    /// <exception cref="ModServerRefusedException">
    /// <see cref="ModServerRefusal.Conflict"/>: the draft is busy receiving or committing, or what it received could not be deleted;
    ///  <see cref="ModServerRefusal.NotFound"/>: there is no such draft.
    /// </exception>
    /// <exception cref="HttpRequestException">The mod server could not be reached, or failed otherwise.</exception>
    /// <exception cref="TaskCanceledException">The mod server did not answer in time, or the step was cancelled.</exception>
    public async Task CancelAsync(DiscoveredApi api, Guid modId, CancellationToken cancellationToken)
    {
        using HttpResponseMessage response = await _sender.SendAsync(api, new CancelModDraftRequest(modId), cancellationToken);
    }

    /// <summary>
    /// The drafts on <paramref name="api"/> that were started and never committed, the one active last first.
    /// </summary>
    /// <exception cref="HttpRequestException">The mod server could not be reached, or failed.</exception>
    /// <exception cref="TaskCanceledException">The mod server did not answer in time, or the step was cancelled.</exception>
    /// <exception cref="JsonException">The answer was not a list of drafts.</exception>
    public async Task<IReadOnlyList<ModDraft>> GetDraftsAsync(DiscoveredApi api, CancellationToken cancellationToken)
    {
        using HttpResponseMessage response = await _sender.SendAsync(api, new GetModDraftsRequest(), cancellationToken);

        return await response.Content.ReadFromJsonAsync<List<ModDraft>>(_jsonOptions, cancellationToken) ?? [];
    }
}
