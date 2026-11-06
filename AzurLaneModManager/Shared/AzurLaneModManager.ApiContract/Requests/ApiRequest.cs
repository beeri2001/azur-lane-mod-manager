namespace AzurLaneModManager.ApiContract.Requests;

/// <summary>
/// One request to the Api.
/// Every request says which route it is for, so the Api's endpoints and its clients cannot disagree about a path: each concrete request has a route template (for
///  the Api to map) and the actual path of one request (for a client to send).
/// </summary>
public abstract class ApiRequest
{
    public abstract HttpMethod Method { get; }

    /// <summary>
    /// The path of this request, starting with a slash, for example "/mods".
    /// </summary>
    public abstract string Path { get; }

    /// <summary>
    /// The HTTP request to send to the Api at this address, with the request's body when it has one.
    /// </summary>
    public HttpRequestMessage ToHttpRequest(Uri apiBaseUri) =>
        new HttpRequestMessage(Method, new Uri(apiBaseUri, Path)) { Content = CreateContent() };

    /// <summary>
    /// The body of the request, or null when it has none.
    /// A body can only be sent once, so every call creates a new one.
    /// </summary>
    protected virtual HttpContent? CreateContent() =>
        null;
}
