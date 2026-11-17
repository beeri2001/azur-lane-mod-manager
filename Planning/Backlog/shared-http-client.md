# The services' HTTP clients through dependency injection

- **Status:** Open (2026-11-17)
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

## Done when

- None of the four services creates an `HttpClient` or a handler itself.
- Both apps still find the mod server, check its build and the updates, and fetch the resources' versions.
