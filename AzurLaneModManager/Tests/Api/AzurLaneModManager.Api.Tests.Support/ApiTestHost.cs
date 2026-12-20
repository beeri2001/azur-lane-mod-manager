using System.Net.Http.Json;
using AzurLaneModManager.Api.FetchableResources;
using AzurLaneModManager.Api.Networking;
using AzurLaneModManager.Api.Storage;
using AzurLaneModManager.Api.Updates;
using AzurLaneModManager.ApiContract;
using AzurLaneModManager.ApiContract.Requests;
using AzurLaneModManager.ApiContract.Requests.Drafts;
using AzurLaneModManager.ApiContract.Requests.ModGroups;
using AzurLaneModManager.ApiContract.Requests.Mods;
using AzurLaneModManager.Characters.Data;
using AzurLaneModManager.Mods;
using AzurLaneModManager.Mods.Drafts;
using AzurLaneModManager.Mods.Groups;
using AzurLaneModManager.Ships.Data;
using AzurLaneModManager.Tests.Support.Catalogs;
using AzurLaneModManager.Tests.Support;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace AzurLaneModManager.Api.Tests.Support;

/// <summary>
/// The real Api, running in-process over one data directory.
/// The Api reads its storage settings before its host is built, and a local settings file (not in git) may point at a real catalog, so the directory is passed the
///  one way that wins over that file: environment variables, set only while the Api starts.
/// After starting, the host checks where the Api really stores its data, and refuses to go on when that is not inside the given directory.
/// Never send it a stop or restart request: the Api's Program runs the server and acts on it, and a restart builds a server that reads the real settings.
/// </summary>
public sealed class ApiTestHost : IAsyncDisposable
{
    private const string DataDirectoryVariable = "Storage__DataDirectory";
    private const string DatabasePathVariable = "Storage__DatabasePath";
    private const string ModLibraryDirectoryVariable = "Storage__ModLibraryDirectory";
    private const string ShipDatabasePathVariable = "Storage__ShipDatabasePath";
    private const string CharacterDatabasePathVariable = "Storage__CharacterDatabasePath";
    private const string UpdatesDirectoryVariable = "Storage__UpdatesDirectory";

    // Environment variables are shared by the whole process: two hosts starting at the same time would mix them up.
    private static readonly SemaphoreSlim StartGate = new SemaphoreSlim(1, 1);

    private readonly WebApplicationFactory<Program> _factory;

    private ApiTestHost(WebApplicationFactory<Program> factory)
    {
        _factory = factory;
        Client = factory.CreateClient();
    }

    public HttpClient Client { get; }

    public IServiceProvider Services => _factory.Services;

    /// <summary>
    /// Start an Api that keeps its databases and its mod library in <paramref name="dataDirectory"/>.
    /// <paramref name="replaceServices"/> can then replace the Api's services, such as its GitHub clients with stand-ins (which otherwise cannot reach GitHub).
    /// </summary>
    /// <exception cref="InvalidOperationException">
    /// The Api's storage is not inside <paramref name="dataDirectory"/>.
    /// </exception>
    public static async Task<ApiTestHost> StartAsync(string dataDirectory, Action<IServiceCollection>? replaceServices = null)
    {
        string fullDataDirectory = Path.GetFullPath(dataDirectory);
        Dictionary<string, string> variables = new Dictionary<string, string>
        {
            [DataDirectoryVariable] = fullDataDirectory,
            [DatabasePathVariable] = Path.Combine(fullDataDirectory, "catalog.db"),
            [ModLibraryDirectoryVariable] = Path.Combine(fullDataDirectory, "ModLibrary"),
            [ShipDatabasePathVariable] = Path.Combine(fullDataDirectory, "ships.db"),
            [CharacterDatabasePathVariable] = Path.Combine(fullDataDirectory, "characters.db"),
            [UpdatesDirectoryVariable] = Path.Combine(fullDataDirectory, "Updates")
        };

        await StartGate.WaitAsync(TestContext.Current.CancellationToken);
        Dictionary<string, string?> previousValues = [];
        try
        {
            foreach ((string name, string value) in variables)
            {
                previousValues[name] = Environment.GetEnvironmentVariable(name);
                Environment.SetEnvironmentVariable(name, value);
            }

            WebApplicationFactory<Program> factory = new WebApplicationFactory<Program>().WithWebHostBuilder(builder => ConfigureHost(builder, replaceServices));
            try
            {
                // Reading the services starts the Api, while the variables are still set.
                StorageLocations storageLocations = factory.Services.GetRequiredService<StorageLocations>();
                EnsureInside(fullDataDirectory, storageLocations.DatabasePath);
                EnsureInside(fullDataDirectory, storageLocations.ModLibraryDirectory);
                EnsureInside(fullDataDirectory, storageLocations.ShipDatabasePath);
                EnsureInside(fullDataDirectory, storageLocations.CharacterDatabasePath);
                EnsureInside(fullDataDirectory, storageLocations.UpdatesDirectory);
            }
            catch
            {
                await factory.DisposeAsync();

                throw;
            }

            return new ApiTestHost(factory);
        }
        finally
        {
            foreach ((string name, string? value) in previousValues)
                Environment.SetEnvironmentVariable(name, value);

            StartGate.Release();
        }
    }

    /// <summary>
    /// A new client for this Api whose requests pass through <paramref name="handlers"/> first, in order.
    /// Its base address is the same as <see cref="Client"/>'s.
    /// </summary>
    public HttpClient CreateClient(params DelegatingHandler[] handlers) =>
        _factory.CreateDefaultClient(handlers);

    /// <summary>
    /// Send a request to the Api.
    /// </summary>
    public Task<HttpResponseMessage> SendAsync(ApiRequest request) =>
        Client.SendAsync(request.ToHttpRequest(Client.BaseAddress!), TestContext.Current.CancellationToken);

    /// <summary>
    /// The mods, as the Api lists them for a <see cref="GetModsRequest"/>.
    /// </summary>
    public async Task<List<Mod>> GetModsAsync()
    {
        using HttpResponseMessage response = await SendAsync(new GetModsRequest());

        return await ReadJsonAsync<List<Mod>>(response);
    }

    /// <summary>
    /// The mod groups with their members, as the Api lists them for a <see cref="GetModGroupsRequest"/>.
    /// </summary>
    public async Task<List<ModGroup>> GetModGroupsAsync()
    {
        using HttpResponseMessage response = await SendAsync(new GetModGroupsRequest());

        return await ReadJsonAsync<List<ModGroup>>(response);
    }

    /// <summary>
    /// The open drafts, as the Api lists them for a <see cref="GetModDraftsRequest"/>.
    /// </summary>
    public async Task<List<ModDraft>> GetDraftsAsync()
    {
        using HttpResponseMessage response = await SendAsync(new GetModDraftsRequest());

        return await ReadJsonAsync<List<ModDraft>>(response);
    }

    /// <summary>
    /// The directory where the Api keeps the files of the mod or draft with this id and name.
    /// </summary>
    public string GetModDirectory(Guid modId, string name) =>
        Services.GetRequiredService<ModLibraryStorage>().GetModDirectory(new ModDraft { Id = modId, Name = name });

    /// <summary>
    /// Read a response's JSON body the way the apps do.
    /// </summary>
    public static async Task<T> ReadJsonAsync<T>(HttpResponseMessage response)
    {
        T? value = await response.Content.ReadFromJsonAsync<T>(ApiJson.CreateOptions(), TestContext.Current.CancellationToken);

        return value ?? throw new InvalidOperationException($"The response had no {typeof(T).Name}.");
    }

    public async ValueTask DisposeAsync()
    {
        Client.Dispose();
        CatalogConnectionPool.Clear(Services);
        CatalogConnectionPool.Clear<ShipCatalogDbContext>(Services);
        CatalogConnectionPool.Clear<CharacterCatalogDbContext>(Services);
        await _factory.DisposeAsync();
    }

    private static void ConfigureHost(IWebHostBuilder builder, Action<IServiceCollection>? replaceServices)
    {
        builder.ConfigureTestServices(KeepOffTheNetwork);
        if (replaceServices is not null)
            builder.ConfigureTestServices(replaceServices);
    }

    // No mDNS announcements from tests, and no questions to GitHub: its clients answer as if GitHub could not be reached, and the fetchable resources are not fetched
    //  on their own (a test fetches the ship data itself, from a stand-in, or asks the Api to fetch, which is then unreachable).
    private static void KeepOffTheNetwork(IServiceCollection services)
    {
        ServiceDescriptor[] networkServices = services.Where(IsNetworkService).ToArray();
        foreach (ServiceDescriptor networkService in networkServices)
            services.Remove(networkService);

        services.AddSingleton(new GitHubReleaseClient(new FakeHttpClientFactory(new HttpClient(new UnreachableHandler()))));
        services.AddHttpClient(ReleaseFileDownloader.HttpClientName).ConfigurePrimaryHttpMessageHandler(CreateUnreachableHandler);
        services.RemoveAll<GitHubFetchableResourceClient>();
        services.AddSingleton(serviceProvider => new GitHubFetchableResourceClient(new FakeHttpClientFactory(new HttpClient(new UnreachableHandler())), serviceProvider.GetRequiredService<FetchableResourceSettings>()));

        static bool IsNetworkService(ServiceDescriptor descriptor) =>
            descriptor.ImplementationType == typeof(ApiAdvertiser) || descriptor.ImplementationType == typeof(FetchableResourceRefresher);
    }

    private static HttpMessageHandler CreateUnreachableHandler() =>
        new UnreachableHandler();

    private static void EnsureInside(string dataDirectory, string path)
    {
        string fullPath = Path.GetFullPath(path);
        string directoryWithSeparator = Path.TrimEndingDirectorySeparator(dataDirectory) + Path.DirectorySeparatorChar;

        if (!fullPath.StartsWith(directoryWithSeparator, StringComparison.OrdinalIgnoreCase))
            throw new InvalidOperationException($"The Api stores data at '{fullPath}', outside the test's '{dataDirectory}'.");
    }

    private sealed class UnreachableHandler : HttpMessageHandler
    {
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken) =>
            throw new HttpRequestException("The tests do not reach GitHub.");
    }
}
