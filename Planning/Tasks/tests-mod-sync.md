# Tests for the phone's sync (`ModSyncService`)

- **Backlog item:** [Automated tests in the repository](../Backlog/automated-tests.md) ("the sync follows")
- **Branch:** `feature/mobile-service-tests`
- **Status:** Done (2026-10-07), implemented locally (no cloud session). The MuMu check found that Android reports an
  unreachable Api as a `WebException`; the sync treats it like `HttpRequestException` now, and the tests make both kinds
  of failure (`ConnectionFailurePlatform`). Not seen on MuMu: the "Syncing... x of y files" text, since 16 small files
  sync before the screen can be read; the progress itself is covered by a test.

## Goal

Make the phone's sync testable off the device and cover it with xUnit tests against the real Api, run in-process. The
`ModSync` project becomes plain `net10.0`, the way `ModInstall` did. `ModSyncService` stops writing display text and
reports facts instead, which the home page turns into the texts it shows today. The device suite in the scratchpad
(`emulator-sync-tests4.sh`, S1-S11 and E1-E3) is the source of the cases.

## Decisions

Settled with the user on 2026-10-07:

- **The discovery types move to Core.** `DiscoveredApi`, `ApiDiscoveryState` and `ApiDiscoveryStateChanged` move to
  `AzurLaneModManager.Core.Discovery`, next to `ApiDiscovery`. The DesktopApp will have to find the Api too. A new interface
  `IApiDiscovery` (`State`, `Api`) goes there as well. The Android `ApiDiscoveryService` implements it and stays in
  `ApiIntegration`. `ModSyncService` depends on `IApiDiscovery` only.
- **The sync reports facts, not text.** `ModSyncService` no longer builds messages, and no exception's `.Message` reaches
  the UI. A `ModSyncStatus` holds:
  - the `ModSyncState`
  - the progress while syncing (files finished, files to download)
  - the result of a finished sync (mods, new, changed, removed, files downloaded, files failed)
  - a `ModSyncFailure` reason when it failed

  `ModSyncService.Status` and `SyncStateChanged` carry it. `MainViewModel` makes the texts, worded as today except that a
  failure is described by its reason. Reviewing the wording itself belongs to
  [review-all-texts.md](../Backlog/review-all-texts.md).
- **`ModSyncFailure`** (explicit, grouped values):
  - `NoApiFound`: discovery has not found the Api.
  - `ApiUnreachable`: no connection, or a timeout.
  - `ApiError`: the Api answered with an error status.
  - `InvalidAnswer`: the answer could not be read (until 2026-11-30 also a path that leaves the mod's directory; see
    `ModsSkipped`).
  - `LocalStorageFailed`: writing on the phone failed.
  - `FilesFailed`: the sync finished, but some files failed.
  - `ModsSkipped` (since 2026-11-30): the sync finished, but skipped mods with a path that leaves their directory.
  - `Unexpected`: anything else. The catch-all stays, so the chip never sticks on "Syncing...".
- **No logging in ModSync.** The two `Android.Util.Log` calls are removed, like ModInstall, which does not log either.
  What a failure was is in the facts it reports.
- **`ModSyncService` gets its `HttpClient` through the constructor.** `MauiProgram` creates it with the 60-second
  timeout. In the tests it talks to the in-process Api through a fault handler.
- **Tests run against the real Api in-process.** They reuse `ApiTestHost` and `TestMod`, which move from `Api.Tests` to a
  new library `Tests/AzurLaneModManager.Api.Tests.Support` (namespace `AzurLaneModManager.Api.Tests.Support`, so
  `Api.Tests` changes only its project reference). Between `ModSyncService` and the Api sits a small `HttpMessageHandler`
  (`FaultInjectingHandler`) that can, per request path:
  - answer 404
  - throw `HttpRequestException`
  - change a file's bytes (a wrong hash)
  - cut a download off halfway
  - hold a request until the test releases it, through a `TaskCompletionSource`
  - change the mod list it passes on (a path that leaves the mod's directory)
- **A changed or renamed mod is made through the Api's own services.** The Api has no edit endpoint, so the test changes
  the mod with `ModCatalogStore.UpsertModAsync` (a higher `Revision`) and `ModLibraryStorage` inside the test host.
- **The phone side is real.** A `ModCatalogFixture` is the phone's catalog, a `TemporaryDirectory` holds the
  `LocalModStorageService` directory, and the event bus is the real `EventBus` (no main thread). A small
  `FakeApiDiscovery` in the test project plays discovery.

## Files

- `AzurLaneModManager.Core/Discovery/`: `DiscoveredApi`, `ApiDiscoveryState`, `ApiDiscoveryStateChanged` (moved), and the
  new `IApiDiscovery`.
- `MobileApp/AzurLaneModManager.MobileApp.ApiIntegration/ApiDiscoveryService.cs`: implements `IApiDiscovery`; the moved
  types are deleted here.
- `MobileApp/AzurLaneModManager.MobileApp.ModSync/`:
  - the csproj becomes `net10.0` and stops referencing ApiIntegration
  - `ModSyncService` changes as described above
  - new `ModSyncStatus`, `ModSyncFailure`, and `ModSyncResult` (the counts of a sync that ran to its end)
  - `SyncStateChanged` carries a `ModSyncStatus`
- `MobileApp/AzurLaneModManager.MobileApp/`:
  - `MauiProgram`: registers `IApiDiscovery`, and `ModSyncService` with its `HttpClient`
  - `MainViewModel`: makes the sync texts from the facts
  - `ModListViewModel`: reads the state from the new event
- `Tests/AzurLaneModManager.Api.Tests.Support/` (new): `ApiTestHost`, `TestMod`, moved from `Api.Tests`.
- `Tests/AzurLaneModManager.MobileApp.ModSync.Tests/` (new): the test classes, `Support/FaultInjectingHandler` (with
  `Support/CutOffStream` for a download that breaks off), `Support/FakeApiDiscovery`, `Support/SyncAssert` (how a sync
  ended), and a `Support/ModSyncFixture` that wires the Api host, the phone catalog, the storage directory and the
  service together. `ApiTestHost` gets `CreateClient(handlers)` for a client whose requests pass through the handler.

## Steps

Every step is one commit that builds and passes all tests on its own (`Scripts/validate-commit.ps1`).

1. Move the discovery types to `Core.Discovery` and add `IApiDiscovery`. `ModSyncService` and `MauiProgram` use the
   interface. No behaviour changes.
2. Replace the sync messages with `ModSyncStatus` and `ModSyncFailure`; `MainViewModel` makes the texts.
3. Make `ModSync` plain `net10.0`: remove the Android logging, and inject the `HttpClient`.
4. Move `ApiTestHost` and `TestMod` into `Tests/AzurLaneModManager.Api.Tests.Support`.
5. Add `Tests/AzurLaneModManager.MobileApp.ModSync.Tests` with the cases below.
6. Check on MuMu with the 6-mod test catalog: a first sync and a no-op sync, the home chip's texts while syncing and
   after, and a failed sync with the Api stopped. Then update the docs.

## Cases

### A normal sync

- **First sync:** the phone's catalog equals the Api's, and every file and preview is in the mod's directory with the
  hash the catalog names. The status ends as `Synced` with the right counts. `ModCatalogChanged` lists every mod as added.
- **Nothing changed:** a second sync downloads nothing and reports zero new, changed and removed.
- **Progress:** while syncing, the progress goes up to the number of files to download and never past it.
- **Started by discovery:** an `ApiDiscoveryStateChanged` with `Found` starts a sync; other states do not.

### Changes on the Api

- **Added mod:** only the new mod's files are downloaded.
- **Removed mod:** it leaves the phone's catalog, and its directory is deleted.
- **Changed mod:** a mod with a higher revision and one changed file downloads only that file; the unchanged files
  stay. The changed mod is reported as changed.
- **Renamed mod:** the mod's directory is renamed with it, and its files are not downloaded again.
- **Preview changed or removed:** the new preview is downloaded, and a removed one is gone from the phone.

### Files on the phone

- **A file deleted by hand** is downloaded again by the next sync.
- **A file with the wrong size** is downloaded again.

### Failures

- **One file answers 404:** the other files are downloaded. The status is `Failed` with `FilesFailed` and one failed
  file, and the next sync (without the fault) downloads it.
- **Wrong hash:** the file is not kept, and no `.download` file is left. It counts as a failed file.
- **Download cut off halfway:** nothing of it is left, and the next sync completes it.
- **The mod list cannot be fetched:** the status is `Failed` with `ApiUnreachable`, and the phone's catalog and files are
  unchanged.
- **The Api answers an error status** for the mod list: `Failed` with `ApiError`.
- **No Api found:** `Failed` with `NoApiFound`, and nothing is requested.
- **A path that leaves the mod's directory** (changed 2026-11-30): that mod is skipped (a new one is not added, a changed
  one stays at its last version), the others sync, the status is `Failed` with `ModsSkipped` and the skipped count, and
  nothing is written outside the storage directory.

### Only one sync at a time

- A second `SyncAsync` while a sync runs (held by the fault handler) returns at once without fetching anything. The
  first sync then finishes normally.

## Out of scope

- `ApiDiscoveryService` itself (mDNS, the subnet scan): it stays Android-only and untested here.
- Changing what the sync does (no upload from the phone, no new behaviour). When a test shows a real bug, ask before
  changing a test or the code (see [CLAUDE.md](../../CLAUDE.md)).
- The wording of the texts beyond keeping today's.

## Done when

- `dotnet build AzurLaneModManager.sln` (with the JDK and Android SDK properties) has zero warnings.
- `dotnet test --solution AzurLaneModManager.sln` passes three runs in a row.
- `Scripts/validate-commit.ps1` passes for every commit.
- The MuMu check in step 6 passes.

## Docs

- [automated-tests.md](../Backlog/automated-tests.md): the sync is covered; its status and README row.
- [README.md](README.md) in this directory: this task's row.
- [mobile-api-contract.md](../mobile-api-contract.md) and [architecture-overview.md](../architecture-overview.md),
  where they describe discovery or sync types that moved.
