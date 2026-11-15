using Microsoft.AspNetCore.Http.Features;

namespace AzurLaneModManager.Api.Endpoints;

/// <summary>
/// One endpoint of the Api.
/// It registers its route with <see cref="Map"/>, and a method called HandleAsync handles the requests (Handle, when it waits for nothing).
/// HandleAsync is not part of this base class on purpose: minimal APIs give a handler the parameters it asks for (route values, services, the cancellation token),
///  so every endpoint declares its own.
/// </summary>
public abstract class ApiEndpoint
{
    /// <summary>
    /// Registers the endpoint's route, with its handling method, on the application.
    /// </summary>
    public abstract void Map(WebApplication app);

    /// <summary>
    /// Lets the request's body be of any size: a mod's bundles, and its preview, can be far larger than the server's default limit for a request body.
    /// Not every server has such a limit (the in-process test server has none).
    /// </summary>
    protected static void AllowAnyBodySize(HttpContext httpContext)
    {
        IHttpMaxRequestBodySizeFeature? bodySizeLimit = httpContext.Features.Get<IHttpMaxRequestBodySizeFeature>();
        if (bodySizeLimit is not null)
            bodySizeLimit.MaxRequestBodySize = null;
    }
}
