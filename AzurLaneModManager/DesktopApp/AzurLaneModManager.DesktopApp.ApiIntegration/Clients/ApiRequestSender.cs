using System.Net;
using AzurLaneModManager.ApiContract.Requests;
using AzurLaneModManager.ApiSearch.Connection;
using AzurLaneModManager.ApiSearch.Discovery;
using AzurLaneModManager.Events;

namespace AzurLaneModManager.DesktopApp.ApiIntegration.Clients;

/// <summary>
/// Sends the steps of uploads, edits and downloads to a mod server (for <see cref="ModDraftClient"/>, <see cref="ModEditClient"/> and
///  <see cref="ModDownloadClient"/>): an answer in which the mod server names why it refused the step becomes a <see cref="ModServerRefusedException"/>.
/// </summary>
public sealed class ApiRequestSender
{
    // The answers in which the mod server says why it refused a step; any other failure is an HttpRequestException.
    private static readonly IReadOnlyDictionary<HttpStatusCode, ModServerRefusal> RefusalsByStatusCode = new Dictionary<HttpStatusCode, ModServerRefusal>
    {
        [HttpStatusCode.BadRequest] = ModServerRefusal.Invalid,
        [HttpStatusCode.NotFound] = ModServerRefusal.NotFound,
        [HttpStatusCode.Conflict] = ModServerRefusal.Conflict
    };

    private readonly HttpClient _httpClient;

    public ApiRequestSender(HttpClient httpClient)
    {
        _httpClient = httpClient;
    }

    /// <summary>
    /// Send <paramref name="request"/> to <paramref name="api"/>.
    /// Returns the answer, which the caller disposes, when the mod server took the step.
    /// </summary>
    /// <exception cref="ModServerRefusedException">The mod server refused the step for a reason it names.</exception>
    /// <exception cref="HttpRequestException">The mod server could not be reached, or failed otherwise.</exception>
    /// <exception cref="TaskCanceledException">The mod server did not answer in time, or the step was cancelled.</exception>
    public Task<HttpResponseMessage> SendAsync(DiscoveredApi api, ApiRequest request, CancellationToken cancellationToken) =>
        SendAsync(api, request, HttpCompletionOption.ResponseContentRead, cancellationToken);

    /// <summary>
    /// Send <paramref name="request"/> to <paramref name="api"/> for a download: the answer is returned once its headers have arrived, and its body is read from it as
    ///  a stream, not held in memory first.
    /// </summary>
    /// <exception cref="ModServerRefusedException">The mod server refused the step for a reason it names.</exception>
    /// <exception cref="HttpRequestException">The mod server could not be reached, or failed otherwise.</exception>
    /// <exception cref="TaskCanceledException">The mod server did not answer in time, or the step was cancelled.</exception>
    public Task<HttpResponseMessage> SendForDownloadAsync(DiscoveredApi api, ApiRequest request, CancellationToken cancellationToken) =>
        SendAsync(api, request, HttpCompletionOption.ResponseHeadersRead, cancellationToken);

    private async Task<HttpResponseMessage> SendAsync(DiscoveredApi api, ApiRequest request, HttpCompletionOption completionOption, CancellationToken cancellationToken)
    {
        using HttpRequestMessage httpRequest = request.ToHttpRequest(api.BaseUri);
        HttpResponseMessage response = await _httpClient.SendAsync(httpRequest, completionOption, cancellationToken);
        if (response.IsSuccessStatusCode)
            return response;

        HttpStatusCode statusCode = response.StatusCode;
        response.Dispose();

        if (RefusalsByStatusCode.TryGetValue(statusCode, out ModServerRefusal refusal))
            throw new ModServerRefusedException(refusal);

        throw new HttpRequestException($"The mod server answered {(int)statusCode}.", null, statusCode);
    }

    public static class Factory
    {
        // A file upload may take a while over a slow network; a mod server that stops answering still ends the step.
        private static readonly TimeSpan RequestTimeout = TimeSpan.FromMinutes(10);

        /// <summary>
        /// A sender for a mod server on this PC or the local network: without the system's proxy, as the identity check.
        /// A request that cannot connect to the found mod server loses it, so the app searches again (<see cref="ApiConnectionLossHandler"/>).
        /// </summary>
        public static ApiRequestSender ForLocalNetwork(ApiSearchState searchState, IEventBus eventBus) =>
            new ApiRequestSender(new HttpClient(new ApiConnectionLossHandler(searchState, eventBus, new SocketsHttpHandler { UseProxy = false })) { Timeout = RequestTimeout });
    }
}
