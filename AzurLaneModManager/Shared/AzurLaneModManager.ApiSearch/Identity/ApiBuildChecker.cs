using System.Net.Http.Json;
using System.Text.Json;
using AzurLaneModManager.ApiContract;
using AzurLaneModManager.ApiContract.Requests.Versions;

namespace AzurLaneModManager.ApiSearch.Identity;

/// <summary>
/// Asks the Api which build it is (<see cref="GetVersionRequest"/>) and compares it with the app's own (<see cref="AppBuild"/>): the apps and the Api share models,
///  routes and the storage layout, so an app only works with an Api built from the same commit.
/// </summary>
public sealed class ApiBuildChecker
{
    /// <summary>
    /// The name of the <see cref="HttpClient"/> the checks use, registered without a time limit: each check sets its own.
    /// </summary>
    public const string HttpClientName = nameof(ApiBuildChecker);

    private readonly AppBuild _appBuild;
    private readonly IHttpClientFactory _httpClientFactory;
    private readonly JsonSerializerOptions _jsonOptions = ApiJson.CreateOptions();

    public ApiBuildChecker(AppBuild appBuild, IHttpClientFactory httpClientFactory)
    {
        _appBuild = appBuild;
        _httpClientFactory = httpClientFactory;
    }

    /// <summary>
    /// How the build of the Api at <paramref name="baseUri"/> compares with the app's, waiting at most <paramref name="timeout"/> for the answer.
    /// </summary>
    public async Task<ApiBuildMatch> CompareAsync(Uri baseUri, TimeSpan timeout)
    {
        HttpClient httpClient = _httpClientFactory.CreateClient(HttpClientName);
        using CancellationTokenSource timeoutSource = new CancellationTokenSource(timeout);

        try
        {
            using HttpRequestMessage request = new GetVersionRequest().ToHttpRequest(baseUri);
            using HttpResponseMessage response = await httpClient.SendAsync(request, timeoutSource.Token);

            // An Api from before builds were compared does not know the route.
            if (!response.IsSuccessStatusCode)
                return ApiBuildMatch.OtherBuild;

            ApiVersion? version = await response.Content.ReadFromJsonAsync<ApiVersion>(_jsonOptions, timeoutSource.Token);
            if (version is null)
                return ApiBuildMatch.OtherBuild;

            return IsSameBuild(version.BuildCommit) ? ApiBuildMatch.SameBuild : ApiBuildMatch.OtherBuild;
        }
        // An answer that is not an Api's version (or in a character set that cannot be read).
        catch (Exception exception) when (exception is JsonException or NotSupportedException)
        {
            return ApiBuildMatch.OtherBuild;
        }
        // Also a connection that broke while the answer was read (an IOException).
        catch (Exception exception) when (exception is HttpRequestException or OperationCanceledException or IOException)
        {
            return ApiBuildMatch.NoAnswer;
        }
    }

    // A build that does not know its commit cannot be told apart from another, so it counts as the same.
    private bool IsSameBuild(string? apiCommit) =>
        apiCommit is null || _appBuild.Commit is null || string.Equals(apiCommit, _appBuild.Commit, StringComparison.OrdinalIgnoreCase);
}
