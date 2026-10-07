namespace AzurLaneModManager.Api.Endpoints;

/// <summary>
/// One endpoint of the Api. It registers its route with <see cref="Map"/>, and a method called HandleAsync handles the
/// requests. HandleAsync is not part of this base class on purpose: minimal APIs give a handler the parameters it asks
/// for (route values, services, the cancellation token), so every endpoint declares its own.
/// </summary>
public abstract class ApiEndpoint
{
    /// <summary>
    /// Registers the endpoint's route, with its HandleAsync method, on the application.
    /// </summary>
    public abstract void Map(WebApplication app);
}
