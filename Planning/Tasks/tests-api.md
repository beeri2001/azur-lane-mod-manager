# Integration tests for the Api

- **Backlog items:** [Tests for the Api's draft endpoints](../Backlog/api-draft-tests.md),
  [Automated tests in the repository](../Backlog/automated-tests.md)
- **Branch:** `cloud/feature/tests-api`, created from `cloud/develop`
- **Status:** Done (2026-09-30), implemented locally. The upload endpoint did need the body size change (decision 2):
  the in-process test server has no request body limit.
- **Needs first:** [tests-core-mvvm-data.md](tests-core-mvvm-data.md) merged into `cloud/develop` (same test style and
  helpers; this project may copy the small `TemporaryDirectory` helper rather than reference that project)

## Goal

The Api gets a test project that runs the real Api in-process (`WebApplicationFactory`) against a temporary data
directory and checks its endpoints over HTTP: the draft flow (upload, commit, cancel), reading mods and files, deleting
mods, and the stale-directory endpoints. The cases replace a throwaway console client that ran 62 checks against a live
Api, plus manual `curl` runs; they are listed in [../Backlog/api-draft-tests.md](../Backlog/api-draft-tests.md) and
repeated below with the details a test needs.

## Decisions

- **Project:** `Tests/AzurLaneModManager.Api.Tests/AzurLaneModManager.Api.Tests.csproj`, `net10.0`, in the `Tests`
  solution folder. xUnit v3 (same packages and versions as `Tests/AzurLaneModManager.Tests`) plus
  `Microsoft.AspNetCore.Mvc.Testing`. References the Api and Core projects. Directories: `Drafts/`, `Mods/`,
  `StaleDirectories/`, `Support/`. One test class per area, method names as plain sentences (see the other task).
- **Production code changes, only these two:**
  1. `public partial class Program;` at the end of `Api/AzurLaneModManager.Api/Program.cs`, with a one-line comment
     (the tests start the Api through it). Needed because the top-level `Program` class is internal.
  2. Only if it turns out to be needed: `UploadModDraftFileEndpoint` does
     `httpContext.Features.Get<IHttpMaxRequestBodySizeFeature>()!`. If the test server does not provide that feature,
     every upload fails with a `NullReferenceException`. In that case change it to set the limit only when the feature
     exists (`?.` or an `is not null` check), with a comment that not every server has a request body limit. Check this
     first, and mention it in the report either way.
  Anything else that looks wrong in the Api: keep the test, skip it with `Skip = "Bug: ..."`, and report it.
- **No command-line commands.** The Api had `import`, `remove`, `formats` and `firewall` commands; none are left
  in the Api (`import` and `remove` are in `AzurLaneModManager.Api.PrototypingApp`; `firewall`, the last, was removed
  on 2026-12-22). Tests never run them and never go through `Program`'s argument handling. A test fills its catalog through
  the draft endpoints (start, upload, commit). For setups the endpoints cannot make, such as a directory with no catalog
  entry, it uses the services from `factory.Services` (`ModCatalogStore`, `ModDraftStore`, `ModLibraryStorage`) or plain
  file operations inside its temporary directory.
- **Pointing the Api at a temporary directory (important, the user's real catalog is at stake).** `Program.cs` reads
  the storage settings before the host is built. It also adds `appsettings.Local.json` after the defaults; on the user's
  PC that file is not in git and points to the real catalog. Configuration added by the factory (`UseSetting`,
  `ConfigureAppConfiguration`) is either not visible yet at that moment or is overridden by the local file. Environment
  variables are added by `Program` after the local file, so they win. Therefore:
  - A helper `ApiTestHost` (in `Support/`) starts one Api over one data directory. It sets the environment variables
    `Storage__DataDirectory`, `Storage__DatabasePath` and `Storage__ModLibraryDirectory` to paths inside the test's
    temporary directory, all three, since the local file may set any of them. It then builds the factory, forcing the
    host to start by reading `factory.Services`, and puts the previous values of the variables back. This all runs
    under one static `SemaphoreSlim`, so two tests starting an Api at the same time cannot mix up their variables.
  - Right after starting, it resolves `StorageLocations` from `factory.Services` and throws when `DatabasePath` or
    `ModLibraryDirectory` is not inside the test's temporary directory. A test must fail rather than touch another
    catalog.
  - `ConfigureTestServices` removes the `ApiAdvertiser` hosted service (no mDNS in tests).
  - Disposing the host clears its own database's connection pool and disposes the factory (changed 2026-10-06: it called
    `SqliteConnection.ClearAllPools()`, which also closed other tests' connections, see
    `Backlog/flaky-catalog-concurrency-test.md`). The temporary directory is deleted by its own `TemporaryDirectory`,
    after the host is disposed.
- **Restart:** a test that needs an Api restart disposes its host and starts a new `ApiTestHost` over the same
  directory.
- **Requests:** use the Core request classes (`StartModDraftRequest`, `UploadModDraftFileRequest`, ...) with
  `request.ToHttpRequest(client.BaseAddress!)`, and read JSON with `ApiJson.CreateOptions()`, as the apps do.
- **Test mods are generated:** a few small files of known bytes per mod (hashes computed in the test with SHA-256,
  lower-case hex, as `ModLibraryStorage` does), and a real minimal PNG and JPEG as previews: the Api checks the first
  bytes. Never the user's mod library.
- **Concurrency without timing:** the cases that need "a file is still being received" use a `Stream` whose first
  `ReadAsync` signals a `TaskCompletionSource` ("reading started") and then waits for another one ("go on"). These cases
  call `ModDraftService` from `factory.Services` directly: that is where the busy state lives, and over HTTP the test
  cannot tell when the server has started reading. Hang guards as in the other task
  (`WaitAsync(TimeSpan.FromSeconds(30), TestContext.Current.CancellationToken)`).
- **Windows-only cases** (a file held open blocks deleting it on Windows, not on Linux, where the cloud runs as root):
  start with `Assert.SkipUnless(OperatingSystem.IsWindows(), "...")`. They run in the local verification on Windows.

## Steps

1. Add `public partial class Program;` and check whether the upload endpoint's body size feature exists under the test
   server (decision 2 above).
2. Create the project, `Support/ApiTestHost.cs`, `Support/TemporaryDirectory.cs`, and a small `Support/TestMods.cs`
   (make a `ModDraftStart` plus the matching file contents, upload a whole mod and commit it in one call).
3. First test: the safety check itself. Start a host, check that `StorageLocations` points into the temporary
   directory, and that `GET /` answers `AppIdentity.Name`.
4. The cases below, one group at a time, running `dotnet test` after each.
5. Update the docs.

## Cases

### The whole flow

1. Three generated mods, one with a preview. For each: start a draft, send all its files at the same time, send the
   preview when it has one, commit. Every upload answers 200 with the file's hash and length equal to the test's own;
   the commit answers 201 with the mod under the draft's id; the start answered 201 with the id.
2. `GET /mods` lists all three; every file downloads (`GET /mods/{id}/files/{fileId}`) with the bytes that were sent;
   the preview is served with the bytes that were sent and `HasPreviewImage` is true (false for the others).
3. A file download with a `Range` header (the phone resumes interrupted downloads) answers 206 with exactly that part.

### Starting a draft (`POST /mods/drafts`)

1. A name that a mod already has answers 409; a name that an open draft has answers 409 too.
2. 400 for: a name of only spaces; no category; no files; a path that leaves the mod's directory
   (`AssetBundles/../../outside`); the same path twice, also when only the letter case differs.

### Sending files and the preview

1. A file that was not announced answers 400; an announced one answers 200.
2. Sending a file again replaces it (the new hash is stored), and the path matches ignoring letter case.
3. A preview for a draft that did not announce one answers 400.
4. A preview that is neither PNG nor JPEG answers 400 and leaves nothing in the mod's directory (no `preview.*`, no
   temporary file).
5. A file larger than the Kestrel default request limit (40 MB of generated bytes, streamed rather than held in one
   array) uploads with the right hash and length, and the mod commits. Under the test server this proves hashing and
   storing of a big body; the limit itself only exists on Kestrel. Say so in a comment.
6. Two files of one draft sent at the same time both end up received (the draft list shows both hashes).

### Committing (`POST /mods/{id}/draft/commit`)

1. With a file missing, or the announced preview missing, it answers 409, and the problem text names what is missing.
2. With everything there it answers 201. Afterwards, sending a file to the same id answers 404 and committing again
   answers 404.
3. An unknown id answers 404.
4. After a commit the database holds the mod and no draft with that id: `ModDraftStore.GetDraftAsync` is null and
   `ModCatalogStore.GetModAsync` finds the mod.
5. Service level, gated stream: committing while a file of the same draft is still being received throws
   `ModDraftException` with status 409; after the file finishes, the commit works.

### The draft list (`GET /mods/drafts`)

1. Empty at the start.
2. An open draft shows its name, the announced paths, whether a preview was announced, which files arrived (hashes and
   lengths), whether the preview arrived, and a `LastActivityUtc` no older than the test's start.
3. Committed and cancelled drafts are not in it.
4. A draft found again by its name after "losing" its id: the files that did not arrive are visible (announced minus
   received); sending the missing one and committing works; the draft leaves the list.

### Drafts and mods never mix

1. With a draft's id, `GET /mods/{id}`, `GET /mods/{id}/preview` and `GET /mods/{id}/files/{fileId}` answer 404;
   `GET /mods` does not list it; `DELETE /mods/{id}` answers 404 and the draft is still in `GET /mods/drafts`.
2. With a committed mod's id, sending a file, sending a preview, committing and cancelling all answer 404, and the mod
   is still served by `GET /mods/{id}`.

### Cancelling and deleting

1. Cancelling (`DELETE /mods/{id}/draft`) answers 204 and deletes the draft's directory with what arrived; cancelling again
   answers 404.
2. Service level, gated stream: cancelling while a file is being received throws `ModDraftException` with status 409,
   and the draft is still there.
3. Deleting a mod (`DELETE /mods/{id}`) answers 204, deletes its directory, and `GET /mods/{id}` then answers 404;
   deleting it again answers 404.
4. Windows only: deleting a mod while one of its files is held open (`FileShare.None`) answers 409; the mod is still in
   the catalog; after closing the file, deleting again answers 204. This is the "files first" order: a failed delete
   never leaves a directory without a catalog entry.

### Persistence across a restart

1. A draft with one of its two files sent survives a restart: the same id, the received file with the same hash and
   length, the other file still missing.
2. After the restart the second file is accepted and the commit works; the draft is gone from the list and the mod has
   both files.
3. A committed mod survives a restart and its files still download.

### Stale directories (`GET` and `DELETE /stale-directories`)

A directory only counts as stale when nothing in it was written for `ModLibraryStorage.StaleAfter` (10 minutes). Make
directories old by setting the last write time of the directory and everything in it to 11 minutes ago
(`Directory.SetLastWriteTimeUtc`, `File.SetLastWriteTimeUtc`). Never wait.

1. With a committed mod's directory (made old), an open draft's directory (made old) and an old directory that belongs to
   nothing: only the orphan is listed, with its name, file count and total bytes.
2. An orphan directory that is not old yet is not listed.
3. `DELETE /stale-directories` deletes only the orphan, names it in `DeletedNames`, and leaves the mod's and the draft's
   directories; `GET` then lists nothing.
4. Windows only: an orphan with a file held open is reported in `Failures` with its name and a reason, and the rest is
   still deleted.

## Out of scope

- The command-line commands (`import`, `remove`, `formats`, `firewall`) and `ModImporter`: they are being retired.
- mDNS advertising (`ApiAdvertiser`) and the network settings (port, firewall).
- The DesktopApp and every `MobileApp/*` project, including the sync from the app's side (it needs Android).
- A commit that fails halfway because the database write fails: there is no clean way to force it without changing
  production code. Leave it listed as not covered in the backlog file.
- CI workflows, coverage tooling.

## Done when

- `dotnet build Tests/AzurLaneModManager.Api.Tests` succeeds with zero warnings, and so does
  `dotnet build Api/AzurLaneModManager.Api`.
- `dotnet test Tests/AzurLaneModManager.Api.Tests` passes three runs in a row. Only the Windows-only cases and cases
  for reported bugs may be skipped.
- No test writes outside its own temporary directory, and no temporary directory is left behind after the run.
- The branch `cloud/feature/tests-api` is pushed, with commit messages in the style of `CLAUDE.md`.

## Docs

- [../Backlog/api-draft-tests.md](../Backlog/api-draft-tests.md): status "Done: the checks are tests in
  `Tests/AzurLaneModManager.Api.Tests`"; mark which of the "not checked yet" points are now covered and which are not.
- [../Backlog/automated-tests.md](../Backlog/automated-tests.md): the Api part done; `ModInstaller` still open.
- [../Backlog/README.md](../Backlog/README.md): both rows.
- [README.md](README.md) in this directory: this task's status becomes "Done, waiting for review".
