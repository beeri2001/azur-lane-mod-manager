namespace AzurLaneModManager.Api.FetchableResources;

/// <summary>
/// Downloads a resource's file from <see cref="FetchableResourceSettings.BaseAddress"/> and hands it to the resource.
/// Raw files are not GitHub's REST API, so these downloads do not count against its limit of questions an hour.
/// </summary>
public sealed class GitHubFetchableResourceClient
{
    /// <summary>
    /// The name of the <see cref="HttpClient"/> the files are downloaded with.
    /// </summary>
    public const string HttpClientName = nameof(GitHubFetchableResourceClient);

    private const string UserAgent = "AzurLaneModManager";

    private readonly IHttpClientFactory _httpClientFactory;
    private readonly FetchableResourceSettings _settings;

    public GitHubFetchableResourceClient(IHttpClientFactory httpClientFactory, FetchableResourceSettings settings)
    {
        _httpClientFactory = httpClientFactory;
        _settings = settings;
    }

    /// <summary>
    /// Fetch <paramref name="resource"/>'s file and let the resource take it in.
    /// When the file cannot be fetched, is not valid or is too new, the resource keeps what it holds.
    /// </summary>
    /// <exception cref="OperationCanceledException"><paramref name="cancellationToken"/> was cancelled.</exception>
    public async Task<FetchableResourceOutcome> FetchAsync(IFetchableResource resource, CancellationToken cancellationToken)
    {
        Uri address = new Uri(_settings.BaseAddress, resource.FileName);
        try
        {
            using HttpRequestMessage request = new HttpRequestMessage(HttpMethod.Get, address);
            request.Headers.UserAgent.ParseAdd(UserAgent);
            using HttpResponseMessage response = await _httpClientFactory.CreateClient(HttpClientName).SendAsync(request, HttpCompletionOption.ResponseHeadersRead, cancellationToken);
            response.EnsureSuccessStatusCode();
            await using Stream content = await response.Content.ReadAsStreamAsync(cancellationToken);

            bool isStored = await resource.ApplyAsync(content, cancellationToken);

            return isStored ? FetchableResourceOutcome.Updated : FetchableResourceOutcome.AlreadyCurrent;
        }
        catch (HttpRequestException)
        {
            return FetchableResourceOutcome.Unreachable;
        }
        catch (TaskCanceledException) when (!cancellationToken.IsCancellationRequested)
        {
            return FetchableResourceOutcome.Unreachable;
        }
        catch (InvalidDataException)
        {
            return FetchableResourceOutcome.NotValid;
        }
        catch (FetchableResourceTooNewException)
        {
            return FetchableResourceOutcome.TooNew;
        }
    }
}
