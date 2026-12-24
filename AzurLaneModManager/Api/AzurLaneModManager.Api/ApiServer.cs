using AzurLaneModManager.Api.Characters;
using AzurLaneModManager.Api.Drafts;
using AzurLaneModManager.Api.Edits;
using AzurLaneModManager.Api.Endpoints;
using AzurLaneModManager.Api.Endpoints.Characters;
using AzurLaneModManager.Api.Endpoints.FetchableResources;
using AzurLaneModManager.Api.Endpoints.Server;
using AzurLaneModManager.Api.Endpoints.Ships;
using AzurLaneModManager.Api.Endpoints.Updates;
using AzurLaneModManager.Api.FetchableResources;
using AzurLaneModManager.Api.GameFileImport;
using AzurLaneModManager.Api.Networking;
using AzurLaneModManager.Api.Server;
using AzurLaneModManager.Api.Ships;
using AzurLaneModManager.Api.Storage;
using AzurLaneModManager.Api.Updates;
using AzurLaneModManager.ApiContract;
using AzurLaneModManager.ApiContract.Requests.Versions;
using AzurLaneModManager.ApiContract.Updates;
using AzurLaneModManager.Characters.Data;
using AzurLaneModManager.Characters.Fetching;
using AzurLaneModManager.Databases;
using AzurLaneModManager.Mods.Data;
using AzurLaneModManager.Mods.Directories;
using AzurLaneModManager.Releases;
using AzurLaneModManager.Ships.Data;
using AzurLaneModManager.Ships.Fetching;
using Microsoft.AspNetCore.Http.Json;
using FromQueryAttribute = Microsoft.AspNetCore.Mvc.FromQueryAttribute;

namespace AzurLaneModManager.Api;

/// <summary>
/// The Api's web server, with its settings, services and endpoints.
/// <see cref="Program"/> runs it from the command line; another program (the Windows tray program) can run it in its own process.
/// </summary>
public sealed class ApiServer : IAsyncDisposable
{
    /// <summary>
    /// The settings file the server reads from its content root, ASP.NET Core's own name for it; it lists every setting with its default.
    /// </summary>
    public const string SettingsFileName = "appsettings.json";

    private const string LocalSettingsFileName = "appsettings.Local.json";

    private readonly WebApplication _application;

    /// <summary>
    /// Where the Api listens.
    /// </summary>
    public ApiNetworkSettings NetworkSettings { get; }

    /// <summary>
    /// Where the Api keeps its databases, its mod library and the latest release.
    /// </summary>
    public StorageLocations StorageLocations { get; }

    private ApiServer(WebApplication application, ApiNetworkSettings networkSettings, StorageLocations storageLocations)
    {
        _application = application;
        NetworkSettings = networkSettings;
        StorageLocations = storageLocations;
    }

    /// <summary>
    /// Start the server and its mDNS advertising; the task completes once it listens.
    /// </summary>
    public Task StartAsync(CancellationToken cancellationToken) =>
        _application.StartAsync(cancellationToken);

    /// <summary>
    /// Stop the server: it stops listening and lets the requests in progress finish.
    /// </summary>
    public Task StopAsync(CancellationToken cancellationToken) =>
        _application.StopAsync(cancellationToken);

    /// <summary>
    /// Completes when the server is asked to end: through its routes, to stop or restart, or for an update that is unpacked (<see cref="FollowUpdateRequestsAsync"/>).
    /// The program running it then stops it, and for a restart builds a new one.
    /// It is cancelled when the server is released without such a request.
    /// </summary>
    public Task<ServerEnding> EndingRequested =>
        _application.Services.GetRequiredService<ServerEndingService>().Requested;

    /// <summary>
    /// Whether the server was asked, through its routes, to update itself; only a program that can update itself is asked (<see cref="ServerHost.CanUpdateItself"/>).
    /// </summary>
    public ServerUpdateService UpdateRequests =>
        _application.Services.GetRequiredService<ServerUpdateService>();

    /// <summary>
    /// Finds the release's file the server can update itself from, for a program that offers the update itself.
    /// </summary>
    public ServerUpdateFinder UpdateFinder =>
        _application.Services.GetRequiredService<ServerUpdateFinder>();

    /// <summary>
    /// Start the server and run it until it is asked to end (<see cref="EndingRequested"/>), or the process is asked to stop (Ctrl+C, or the operating system ending it);
    ///  the task completes once it has stopped.
    /// </summary>
    /// <param name="processStopping">
    /// Cancelled when the process is asked to stop, also while the server is already stopping for a restart, when the server's own handling of it does nothing.
    /// </param>
    /// <returns>
    /// <see cref="ServerEnding.Restart"/> when the server was asked to restart: the caller then builds a new one, which reads its settings again.
    /// <see cref="ServerEnding.Update"/> when a new version is unpacked (<see cref="FollowUpdateRequestsAsync"/>).
    /// </returns>
    public async Task<ServerEnding> RunAsync(CancellationToken processStopping)
    {
        await _application.StartAsync();
        using CancellationTokenRegistration processRegistration = processStopping.Register(_application.Lifetime.StopApplication);

        // Waiting for the shutdown stops the server once stopping is asked for, by the process or below, so it is stopped only once.
        Task<ServerEnding> requested = EndingRequested;
        Task shutDown = _application.WaitForShutdownAsync();
        if (await Task.WhenAny(requested, shutDown) == shutDown)
            return ServerEnding.Stop;

        _application.Lifetime.StopApplication();
        await shutDown;

        return processStopping.IsCancellationRequested ? ServerEnding.Stop : await requested;
    }

    /// <summary>
    /// Follows the server's update requests for a mod server on its own: unpacks the new version into <paramref name="release"/>'s update directory, and then has
    ///  <see cref="RunAsync"/> end with <see cref="ServerEnding.Update"/>.
    /// The task completes once that is done, or the server is released.
    /// </summary>
    /// <returns>Whether an update is unpacked, also when the server was asked to stop or restart while it was unpacking.</returns>
    public Task<bool> FollowUpdateRequestsAsync(StandaloneRelease release)
    {
        StandaloneServerUpdater updater = new StandaloneServerUpdater(
            UpdateRequests,
            _application.Services.GetRequiredService<ServerEndingService>(),
            new ReleaseTarUnpacker(ReleaseUnpacker.MaximumReleaseSize),
            release.ReleaseDirectory,
            _application.Services.GetRequiredService<ILogger<StandaloneServerUpdater>>());

        return updater.FollowRequestsAsync();
    }

    /// <summary>
    /// Why the mod catalog is refused, or null when it opens; a refused catalog leaves the Api running, but every request that needs it is answered as unavailable.
    /// </summary>
    public Task<DatabaseRefusal?> CheckModCatalogAsync(CancellationToken cancellationToken) =>
        _application.Services.GetRequiredService<ModCatalogDatabase>().CheckAsync(cancellationToken);

    public ValueTask DisposeAsync() =>
        _application.DisposeAsync();

    /// <summary>
    /// Builds the server from its settings: appsettings.json, the local settings file (appsettings.Local.json), environment variables and "--key=value" arguments, each
    ///  overriding the ones before it.
    /// </summary>
    public static class Factory
    {
        /// <summary>
        /// A server that reads its settings files from the running program's own directory, not from the current directory: that can be any directory when Windows, the
        ///  desktop app or a systemd service starts the program.
        /// <paramref name="host"/> says what that program can do.
        /// </summary>
        /// <exception cref="InvalidOperationException">A setting is not valid, such as a port out of range.</exception>
        public static ApiServer Create(string[] settingArguments, ServerHost host)
        {
            WebApplicationOptions options = new WebApplicationOptions { Args = settingArguments, ContentRootPath = AppContext.BaseDirectory };
            WebApplicationBuilder builder = WebApplication.CreateBuilder(options);

            // Machine-specific settings (such as where the database and files go) can live in a file that is not committed.
            builder.Configuration.AddJsonFile(LocalSettingsFileName, optional: true, reloadOnChange: false);

            // Added after the local file, so that environment variables and command-line settings still win over it (a later source overrides an earlier one).
            builder.Configuration.AddEnvironmentVariables();
            builder.Configuration.AddCommandLine(settingArguments);

            StorageLocations storageLocations = StorageLocations.Factory.FromConfiguration(builder.Configuration);
            storageLocations.CreateDirectories();

            // The phone has to reach the Api, so it listens on every network interface, on the port from the configuration.
            ApiNetworkSettings networkSettings = ApiNetworkSettings.Factory.FromConfiguration(builder.Configuration);
            builder.WebHost.ConfigureKestrel(kestrelOptions => kestrelOptions.ListenAnyIP(networkSettings.Port));
            builder.Services.AddSingleton(networkSettings);

            // Only a fake GitHub of a debug build answers over http, and offers its files over http too.
            UpdateSettings updateSettings = UpdateSettings.Factory.FromConfiguration(builder.Configuration);
            bool gitHubAllowsHttpFiles = updateSettings.GitHubApiAddress is not null && updateSettings.GitHubApiAddress.Scheme == Uri.UriSchemeHttp;

            builder.Logging.AddFilter("Microsoft.EntityFrameworkCore", LogLevel.Warning);
            builder.Services.ConfigureHttpJsonOptions(ConfigureJson);
            builder.Services.AddModCatalog(storageLocations.DatabasePath);
            builder.Services.AddShipCatalog(storageLocations.ShipDatabasePath);
            builder.Services.AddSingleton<ShipDataReader>();
            builder.Services.AddSingleton<ShipCatalogService>();
            builder.Services.AddSingleton<IFetchableResource>(services => services.GetRequiredService<ShipCatalogService>());
            builder.Services.AddCharacterCatalog(storageLocations.CharacterDatabasePath);
            builder.Services.AddSingleton<CharacterDataReader>();
            builder.Services.AddSingleton<CharacterCatalogService>();
            builder.Services.AddSingleton<IFetchableResource>(services => services.GetRequiredService<CharacterCatalogService>());
            builder.Services.AddFetchableResources(builder.Configuration);
            builder.Services.AddSingleton(storageLocations);
            builder.Services.AddSingleton<ModDirectoryLayout>();
            builder.Services.AddSingleton<ModLibraryStorage>();
            builder.Services.AddSingleton<ModDraftService>();
            builder.Services.AddSingleton<ModEditService>();
            builder.Services.AddSingleton<GameFileImportStorage>();
            builder.Services.AddHostedService<ApiAdvertiser>();
            builder.Services.AddSingleton<AppBuild>();
            builder.Services.AddSingleton(updateSettings);
            builder.Services.AddHttpClient(GitHubReleaseClient.HttpClientName, ConfigureGitHubReleaseClient);
            builder.Services.AddSingleton(services => new GitHubReleaseClient(services.GetRequiredService<IHttpClientFactory>(), updateSettings.GitHubApiAddress, gitHubAllowsHttpFiles));
            builder.Services.AddSingleton<KeptReleaseStore>();
            builder.Services.AddSingleton<ReleaseFileStorage>();
            builder.Services.AddHttpClient(ReleaseFileDownloader.HttpClientName, ConfigureReleaseFileClient);
            builder.Services.AddSingleton<ReleaseFileDownloader>();
            builder.Services.AddSingleton<ReleaseFileService>();
            builder.Services.AddSingleton(TimeProvider.System);
            builder.Services.AddSingleton<LatestVersionService>();
            builder.Services.AddSingleton<ServerEndingService>();
            builder.Services.AddSingleton(host);
            builder.Services.AddSingleton<ServerUpdateService>();
            builder.Services.AddSingleton<ServerUpdateFinder>();

            WebApplication application = builder.Build();
            application.Use(AnswerRefusedDatabaseAsUnavailableAsync);
            // These three stay the same in every version, so an app can ask them of an Api of another version too.
            application.MapGet(GetIdentityRequest.Route, () => AppIdentity.Name);
            application.MapGet(GetVersionRequest.Route, (AppBuild build) => new ApiVersion { BuildCommit = build.Commit });
            application.MapGet(GetLatestVersionRequest.Route, GetLatestVersionAsync);
            application.MapModEndpoints();
            new GetShipsEndpoint().Map(application);
            new GetCharactersEndpoint().Map(application);
            new GetFetchableResourceVersionsEndpoint().Map(application);
            new RefreshFetchableResourcesEndpoint().Map(application);
            new RefreshOutdatedFetchableResourcesEndpoint().Map(application);
            // Stays the same in every version too, so an app can update itself from an Api of another version.
            new GetReleaseFileEndpoint().Map(application);
            // These three stay the same in every version too, so an app can stop, restart or update a mod server of another version.
            new StopServerEndpoint().Map(application);
            new RestartServerEndpoint().Map(application);
            new UpdateServerEndpoint().Map(application);

            return new ApiServer(application, networkSettings, storageLocations);
        }

        // A refused database (DatabaseRefusedException) stays refused until its file changes, so every request that needs it fails the same way: it is answered as
        //  unavailable, without a text (clients go by the status), and only the log says why.
        // The routes that need no database, such as the identity and the version, still answer, so the apps find the Api and can say what is wrong.
        private static async Task AnswerRefusedDatabaseAsUnavailableAsync(HttpContext context, RequestDelegate next)
        {
            try
            {
                await next(context);
            }
            catch (DatabaseRefusedException exception) when (!context.Response.HasStarted)
            {
                ILogger<ApiServer> logger = context.RequestServices.GetRequiredService<ILogger<ApiServer>>();
                logger.LogWarning(exception, "{Path} is unavailable: {Refusal}.", context.Request.Path, exception.Refusal);
                await TypedResults.Problem(statusCode: StatusCodes.Status503ServiceUnavailable).ExecuteAsync(context);
            }
        }

        private static Task<LatestVersion> GetLatestVersionAsync(LatestVersionService latestVersions, [FromQuery(Name = GetLatestVersionRequest.CommitParameter)] string? commit, CancellationToken cancellationToken) =>
            latestVersions.GetAsync(commit, cancellationToken);

        private static void ConfigureGitHubReleaseClient(HttpClient client) =>
            client.Timeout = GitHubReleaseClient.RequestTimeout;

        // A download stops when it stalls (ReleaseFileDownloader), not after a fixed time that a large file on a slow connection would never meet.
        private static void ConfigureReleaseFileClient(HttpClient client) =>
            client.Timeout = Timeout.InfiniteTimeSpan;

        private static void ConfigureJson(JsonOptions options) =>
            ApiJson.Configure(options.SerializerOptions);
    }
}
