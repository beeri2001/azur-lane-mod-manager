# The services' HTTP clients through dependency injection

- **Status:** Done (2026-11-30)
- **Origin:** found 2026-11-17 while moving the importer's parts to dependency injection (user, 2026-11-17: "What about
  all the other classes that should also be injected through DI?")
- **Related:** [inject-the-ship-and-character-index.md](inject-the-ship-and-character-index.md)

## What

Four services create their own `HttpClient` in a field, each with `new SocketsHttpHandler { UseProxy = false }`:

- `ApiIdentityChecker` and `ApiBuildChecker` (ApiSearch), with no timeout of their own (`Timeout.InfiniteTimeSpan`).
- `FetchableResourceVersionService` (FetchableResources) and `UpdateCheckService` (Updates), each with its own
  `RequestTimeout`.

Everything else gets its `HttpClient` from where it is registered or created: the clients of the mod server through
their `Factory` classes (`ApiRequestSender`, `ModCatalogClient`) or, in the Android app, a registered `HttpClient`
with `ApiConnectionLossHandler`; the Api's GitHub clients in their registration.

## To decide

- **One shared client or one per service.** The timeouts differ, and a shared client has one `Timeout`; a shared one
  needs each request to set its own limit (a `CancellationTokenSource` with `CancelAfter`).
- **How it is registered.** The Android app already registers an `HttpClient` for the mod server, with
  `ApiConnectionLossHandler`; a second plain `HttpClient` registration would replace it. `IHttpClientFactory` with a
  client per service (`AddHttpClient<ApiIdentityChecker>()`) avoids that, but adds the `Microsoft.Extensions.Http`
  package to the shared projects.
- **The proxy setting** (`UseProxy = false`) belongs to the handler, so it goes wherever the handler is set up.

## Decided (user, 2026-11-30)

- `IHttpClientFactory`, with every client of the solution, not only the four services above.
- A named client per service, created for each request (`CreateClient(HttpClientName)`), as `ReleaseFileDownloader`
  already did. The services are singletons, so a typed client (`AddHttpClient<T>()`) would be created once and keep its
  handler for good, and the factory would never renew its connections.

## Done (2026-11-30)

- Each service names its client in a `HttpClientName` constant and takes `IHttpClientFactory`; the time limit is set
  where the client is registered. `ApiIdentityChecker` and `ApiBuildChecker` are no longer `IDisposable`.
- `ApiSearchServiceCollectionExtensions`: `AddLocalNetworkHttpClient` registers a client for the mod server (the managed
  `SocketsHttpHandler`, without the system's proxy), `AddFoundApiHttpClient` adds `ApiConnectionLossHandler` to it,
  and `AddApiChecks` registers the two checkers with their clients. `AddUpdateCheck` (Updates) and
  `AddFetchableResourceVersions` (FetchableResources) do the same for their services.
- The desktop app registers `ModCatalogClient` and `ApiRequestSender` with `AddFoundApiHttpClient`; their `Factory`
  classes are gone. The Android app registers a client for each of its syncs, its update check against the mod server
  and its APK download, instead of one shared `HttpClient`.
- The Api's GitHub clients (`GitHubReleaseClient`, `GitHubFetchableResourceClient`) set their address and headers on
  each request instead of on the client, so the registered client only holds the time limit.
- The tests pass a `FakeHttpClientFactory` (`AzurLaneModManager.Tests.Support`), which gives the test's own client for
  every name.

## Done when

- None of the four services creates an `HttpClient` or a handler itself.
- Both apps still find the mod server, check its build and the updates, and fetch the resources' versions.
