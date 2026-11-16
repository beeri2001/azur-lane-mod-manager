using AzurLaneModManager.ApiSearch.Discovery;
using AzurLaneModManager.Events;

namespace AzurLaneModManager.ApiSearch.Connection;

/// <summary>
/// Sits under an app's client for the Api: a request to the found Api that cannot connect at all (refused, or the name no longer resolves) loses the Api
///  (<see cref="ApiSearchState.TryReportLost(Uri, out DiscoveredApi)"/>) and publishes <see cref="ApiConnectionLost"/>, so the app searches again, for example when the Api was
///  restarted on another port.
/// The request fails for its caller as before.
/// An answer, also an error one, a connection that broke after it was made, and a cancelled request lose nothing: the Api was reached, or may still be.
/// </summary>
public sealed class ApiConnectionLossHandler : DelegatingHandler
{
    private static readonly HashSet<HttpRequestError> ConnectionErrors = [HttpRequestError.ConnectionError, HttpRequestError.NameResolutionError];

    private readonly ApiSearchState _searchState;
    private readonly IEventBus _eventBus;

    /// <param name="searchState">The app's search, whose found Api a failed connection loses.</param>
    /// <param name="eventBus">Where a loss is published.</param>
    /// <param name="innerHandler">The handler that sends the requests.</param>
    public ApiConnectionLossHandler(ApiSearchState searchState, IEventBus eventBus, HttpMessageHandler innerHandler)
        : base(innerHandler)
    {
        _searchState = searchState;
        _eventBus = eventBus;
    }

    protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
    {
        try
        {
            return await base.SendAsync(request, cancellationToken);
        }
        catch (HttpRequestException exception) when (ConnectionErrors.Contains(exception.HttpRequestError) && request.RequestUri is not null)
        {
            if (_searchState.TryReportLost(request.RequestUri, out DiscoveredApi? lostApi))
                _eventBus.Publish(new ApiConnectionLost(lostApi));

            throw;
        }
    }
}
