using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using AzurLaneModManager.ApiContract;
using AzurLaneModManager.ApiContract.Discovery;
using AzurLaneModManager.ApiContract.Requests;
using AzurLaneModManager.Mods;

namespace AzurLaneModManager.DesktopApp.ApiIntegration;

/// <summary>
/// Uploads mods to the mod server in steps, as drafts: start a draft with a mod's metadata, send its files and its
/// preview, then commit it, which adds the mod to the catalog; or cancel it. Also lists the drafts that were never
/// committed.
/// </summary>
public sealed class ModDraftClient
{
    // The answers in which the mod server says why it refused a step; any other failure is an HttpRequestException.
    private static readonly IReadOnlyDictionary<HttpStatusCode, ModDraftRefusal> RefusalsByStatusCode = new Dictionary<HttpStatusCode, ModDraftRefusal>
    {
        [HttpStatusCode.BadRequest] = ModDraftRefusal.Invalid,
        [HttpStatusCode.NotFound] = ModDraftRefusal.NotFound,
        [HttpStatusCode.Conflict] = ModDraftRefusal.Conflict
    };

    private readonly HttpClient _httpClient;
    private readonly JsonSerializerOptions _jsonOptions = ApiJson.CreateOptions();

    public ModDraftClient(HttpClient httpClient)
    {
        _httpClient = httpClient;
    }

    /// <summary>
    /// Start a draft of a mod on <paramref name="api"/> with <paramref name="modId"/>, a new id the mod keeps once
    /// committed. Knowing the id beforehand, the caller can cancel the draft also when the answer never arrived. Sending
    /// the same start again leaves the draft as it is.
    /// </summary>
    /// <exception cref="ModDraftRefusedException">
    /// <see cref="ModDraftRefusal.Conflict"/>: a mod with that name exists or is being drafted, or the id is taken;
    /// <see cref="ModDraftRefusal.Invalid"/>: the metadata or a file path is not valid.
    /// </exception>
    /// <exception cref="HttpRequestException">The mod server could not be reached, or failed otherwise.</exception>
    /// <exception cref="TaskCanceledException">The mod server did not answer in time, or the step was cancelled.</exception>
    public async Task StartAsync(DiscoveredApi api, Guid modId, ModDraftStart start, CancellationToken cancellationToken)
    {
        using HttpResponseMessage response = await SendAsync(api, new StartModDraftRequest(modId, start), cancellationToken);
    }

    /// <summary>
    /// Send one of the files the draft announced, at its game path <paramref name="targetPath"/>. Sending a file again
    /// replaces it. Returns what the mod server stored, with the hash of what it received.
    /// </summary>
    /// <exception cref="ModDraftRefusedException">
    /// <see cref="ModDraftRefusal.Invalid"/>: the draft did not announce the file;
    /// <see cref="ModDraftRefusal.Conflict"/>: the draft is being committed;
    /// <see cref="ModDraftRefusal.NotFound"/>: there is no such draft.
    /// </exception>
    /// <exception cref="HttpRequestException">The mod server could not be reached, or failed otherwise.</exception>
    /// <exception cref="TaskCanceledException">The mod server did not answer in time, or the step was cancelled.</exception>
    /// <exception cref="JsonException">The answer was not a draft's file.</exception>
    public async Task<ModDraftFile> UploadFileAsync(DiscoveredApi api, Guid modId, string targetPath, Stream content, CancellationToken cancellationToken)
    {
        using HttpResponseMessage response = await SendAsync(api, new UploadModDraftFileRequest(modId, targetPath, content), cancellationToken);

        return await response.Content.ReadFromJsonAsync<ModDraftFile>(_jsonOptions, cancellationToken)
            ?? throw new JsonException("The answer held no file.");
    }

    /// <summary>
    /// Send the preview image the draft announced.
    /// </summary>
    /// <exception cref="ModDraftRefusedException">
    /// <see cref="ModDraftRefusal.Invalid"/>: the draft did not announce a preview, or it is not an image the mod server
    /// takes; <see cref="ModDraftRefusal.Conflict"/>: the draft is being committed;
    /// <see cref="ModDraftRefusal.NotFound"/>: there is no such draft.
    /// </exception>
    /// <exception cref="HttpRequestException">The mod server could not be reached, or failed otherwise.</exception>
    /// <exception cref="TaskCanceledException">The mod server did not answer in time, or the step was cancelled.</exception>
    public async Task UploadPreviewAsync(DiscoveredApi api, Guid modId, Stream content, CancellationToken cancellationToken)
    {
        using HttpResponseMessage response = await SendAsync(api, new UploadModDraftPreviewRequest(modId, content), cancellationToken);
    }

    /// <summary>
    /// Finish a draft whose files and preview have all arrived: the mod server adds the mod to its catalog. Returns the
    /// new mod.
    /// </summary>
    /// <exception cref="ModDraftRefusedException">
    /// <see cref="ModDraftRefusal.Conflict"/>: something announced has not arrived, a mod with that name was added in the
    /// meantime, or the draft is busy; <see cref="ModDraftRefusal.NotFound"/>: there is no such draft.
    /// </exception>
    /// <exception cref="HttpRequestException">The mod server could not be reached, or failed otherwise.</exception>
    /// <exception cref="TaskCanceledException">The mod server did not answer in time, or the step was cancelled.</exception>
    /// <exception cref="JsonException">The answer was not a mod.</exception>
    public async Task<Mod> CommitAsync(DiscoveredApi api, Guid modId, CancellationToken cancellationToken)
    {
        using HttpResponseMessage response = await SendAsync(api, new CommitModDraftRequest(modId), cancellationToken);

        return await response.Content.ReadFromJsonAsync<Mod>(_jsonOptions, cancellationToken)
            ?? throw new JsonException("The answer held no mod.");
    }

    /// <summary>
    /// Give up a draft: the mod server forgets it and deletes what it received.
    /// </summary>
    /// <exception cref="ModDraftRefusedException">
    /// <see cref="ModDraftRefusal.Conflict"/>: the draft is busy receiving or committing, or what it received could not
    /// be deleted; <see cref="ModDraftRefusal.NotFound"/>: there is no such draft.
    /// </exception>
    /// <exception cref="HttpRequestException">The mod server could not be reached, or failed otherwise.</exception>
    /// <exception cref="TaskCanceledException">The mod server did not answer in time, or the step was cancelled.</exception>
    public async Task CancelAsync(DiscoveredApi api, Guid modId, CancellationToken cancellationToken)
    {
        using HttpResponseMessage response = await SendAsync(api, new CancelModDraftRequest(modId), cancellationToken);
    }

    /// <summary>
    /// The drafts on <paramref name="api"/> that were started and never committed, the one active last first.
    /// </summary>
    /// <exception cref="HttpRequestException">The mod server could not be reached, or failed.</exception>
    /// <exception cref="TaskCanceledException">The mod server did not answer in time, or the step was cancelled.</exception>
    /// <exception cref="JsonException">The answer was not a list of drafts.</exception>
    public async Task<IReadOnlyList<ModDraft>> GetDraftsAsync(DiscoveredApi api, CancellationToken cancellationToken)
    {
        using HttpResponseMessage response = await SendAsync(api, new GetModDraftsRequest(), cancellationToken);

        return await response.Content.ReadFromJsonAsync<List<ModDraft>>(_jsonOptions, cancellationToken) ?? [];
    }

    // A refusal the mod server names becomes a ModDraftRefusedException, any other failed answer an HttpRequestException.
    private async Task<HttpResponseMessage> SendAsync(DiscoveredApi api, ApiRequest request, CancellationToken cancellationToken)
    {
        using HttpRequestMessage httpRequest = request.ToHttpRequest(api.BaseUri);
        HttpResponseMessage response = await _httpClient.SendAsync(httpRequest, cancellationToken);
        if (response.IsSuccessStatusCode)
            return response;

        HttpStatusCode statusCode = response.StatusCode;
        response.Dispose();

        if (RefusalsByStatusCode.TryGetValue(statusCode, out ModDraftRefusal refusal))
            throw new ModDraftRefusedException(refusal);

        throw new HttpRequestException($"The mod server answered {(int)statusCode}.", null, statusCode);
    }

    public static class Factory
    {
        // A file upload may take a while over a slow network; a mod server that stops answering still ends the step.
        private static readonly TimeSpan RequestTimeout = TimeSpan.FromMinutes(10);

        /// <summary>
        /// A client for a mod server on this PC or the local network: without the system's proxy, as the identity check.
        /// </summary>
        public static ModDraftClient ForLocalNetwork() =>
            new ModDraftClient(new HttpClient(new SocketsHttpHandler { UseProxy = false }) { Timeout = RequestTimeout });
    }
}
