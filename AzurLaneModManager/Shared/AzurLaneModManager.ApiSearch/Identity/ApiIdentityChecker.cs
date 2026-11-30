using AzurLaneModManager.ApiContract;
using AzurLaneModManager.ApiContract.Requests.Versions;

namespace AzurLaneModManager.ApiSearch.Identity;

/// <summary>
/// Asks an address whether it is the Api, so the apps only accept an address that answers with <see cref="AppIdentity.Name"/>.
/// </summary>
public sealed class ApiIdentityChecker
{
    /// <summary>
    /// The name of the <see cref="HttpClient"/> the checks use, registered without a time limit: each check sets its own.
    /// </summary>
    public const string HttpClientName = nameof(ApiIdentityChecker);

    /// <summary>
    /// How long an address normally gets to answer: the Api is on the same network, so it answers quickly or not at all.
    /// </summary>
    public static readonly TimeSpan DefaultTimeout = TimeSpan.FromSeconds(3);

    private readonly IHttpClientFactory _httpClientFactory;

    public ApiIdentityChecker(IHttpClientFactory httpClientFactory)
    {
        _httpClientFactory = httpClientFactory;
    }

    /// <summary>
    /// Whether <paramref name="baseUri"/> answers like the Api within <paramref name="timeout"/>.
    /// </summary>
    public async Task<bool> IsApiAsync(Uri baseUri, TimeSpan timeout) =>
        await AskAsync(baseUri, timeout) == ApiIdentityAnswer.Api;

    /// <summary>
    /// Ask the Api's identity at <paramref name="baseUri"/>, waiting at most <paramref name="timeout"/> for the answer.
    /// </summary>
    public async Task<ApiIdentityAnswer> AskAsync(Uri baseUri, TimeSpan timeout)
    {
        HttpClient httpClient = _httpClientFactory.CreateClient(HttpClientName);
        using CancellationTokenSource timeoutSource = new CancellationTokenSource(timeout);

        try
        {
            using HttpRequestMessage request = new GetIdentityRequest().ToHttpRequest(baseUri);
            using HttpResponseMessage response = await httpClient.SendAsync(request, timeoutSource.Token);

            // Another program's error page is not read at all.
            if (!response.IsSuccessStatusCode)
                return ApiIdentityAnswer.OtherProgram;

            string identity = await response.Content.ReadAsStringAsync(timeoutSource.Token);

            return identity == AppIdentity.Name ? ApiIdentityAnswer.Api : ApiIdentityAnswer.OtherProgram;
        }
        catch (Exception exception) when (exception is HttpRequestException or OperationCanceledException)
        {
            return ApiIdentityAnswer.NoAnswer;
        }
    }
}
