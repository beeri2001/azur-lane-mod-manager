# Tests for Core, Mvvm and Data

- **Backlog item:** [Automated tests in the repository](../Backlog/automated-tests.md)
- **Branch:** `cloud/feature/tests-core-mvvm-data`, created from `cloud/develop`
- **Status:** Done (2026-09-30), reviewed and fixed locally

## Goal

The repository gets its first test project: xUnit tests for the shared libraries `AzurLaneModManager.Core`,
`AzurLaneModManager.Mvvm` and `AzurLaneModManager.Data`. The cases below come from
throwaway checks that were run by hand while building these parts (they are not in the repo), plus the parts that were
never checked. The tests describe the behaviour the code has today; no production code changes.

## Decisions

- **xUnit v3** (`xunit.v3`), with `xunit.runner.visualstudio` and `Microsoft.NET.Test.Sdk`: the latest stable versions,
  written as fixed versions in the project file.
- **One project** for the shared libraries: `Tests/AzurLaneModManager.Tests/AzurLaneModManager.Tests.csproj`,
  `net10.0`, in a new solution folder `Tests` in `AzurLaneModManager.sln`. Directories mirror the code:
  `Core/Events/`, `Core/Mods/`, `Core/AzurLaneFiles/`, `Mvvm/`, `Data/`; namespaces follow the directories
  (`AzurLaneModManager.Tests.Core.Events`, ...). The importer's tests are added to this project later, in `Importing/`.
  The Api gets its own test project in a later task.
- **One test class per type under test** (`EventBusTests`, `ModCatalogStoreTests`, ...). Test method names are plain
  sentences in PascalCase without underscores, for example `DeliversAnEventOnlyToSubscribersOfItsExactType`.
- **No production code changes.** Only public members are tested (no `InternalsVisibleTo`). When a test shows a real
  bug, keep the test, mark it `[Fact(Skip = "Bug: <what is wrong>")]`, and list it in your final report; do not fix the
  bug in this task.
- **Temporary files only.** Every test that touches the disk gets its own directory under `Path.GetTempPath()` (a small
  `TemporaryDirectory : IDisposable` helper in `Support/`) and deletes it at the end. Before deleting a directory that
  held a SQLite database, clear that database's own connection pool (`CatalogConnectionPool.Clear`), otherwise pooled
  connections keep the file locked. Changed 2026-10-06: never `SqliteConnection.ClearAllPools()`, which also closes the
  connections of tests running at the same time (see `Backlog/flaky-catalog-concurrency-test.md`).
- **No timing waits** (see `CLAUDE.md`): order concurrent steps with `TaskCompletionSource`, `SemaphoreSlim` or
  `ManualResetEventSlim`. A guard against a hang is allowed and required where something could block forever:
  `await task.WaitAsync(TimeSpan.FromSeconds(30), TestContext.Current.CancellationToken)`, which fails the test with
  a `TimeoutException` instead of hanging the run.
- The xUnit analyzers' warnings are errors too (`TreatWarningsAsErrors`); fix them, do not suppress them.

## Steps

1. Create the project and add it to the solution (`dotnet new` is fine as a start; bring the file in line with the
   other `.csproj` files). Reference Core, Mvvm and Data.
2. Add `Support/TemporaryDirectory.cs` and whatever small fakes the cases need (an `IErrorReporter` that records, a
   fake main thread for the event bus).
3. Write the cases below, one area at a time, running `dotnet test` after each.
4. Update the docs (see "Docs").

## Cases

### `EventBus` (`AzurLaneModManager.Core/Events/EventBus.cs`)

Construct with `new EventBus(runOnMainThread, handlerFailed)`. For the main thread use a fake: one dedicated thread that
runs the actions queued to it (a `BlockingCollection<Action>`), remembering its managed thread id; `runOnMainThread`
adds to the queue. Test events are small `AppEvent` subclasses in the test file (`Ping` with an `int Value`, `Pong`).

1. A subscriber receives the event type it subscribed to.
2. An event of another type reaches only the subscribers of that type; subscribing to a base type does not receive
   subclasses (exact type only).
3. After disposing the subscription (twice: the second `Dispose` does nothing), nothing more is delivered.
4. A handler that throws is passed to `handlerFailed`, and the next handler still runs; `Publish` does not throw.
5. A handler that disposes its own subscription and adds a new one during a publish: the change counts from the next
   publish (publish twice; the new handler ran once).
6. `EventDelivery.OnMainThread`: publishing from a thread-pool thread runs the handler on the fake main thread.
7. `Subscribe(..., EventDelivery.OnMainThread)` on a bus created without `runOnMainThread` throws
   `InvalidOperationException`; a normal subscription on that bus works.
8. Concurrency: 200 parallel iterations each subscribe, publish 50 times and dispose; no exception, and after all have
   finished one more publish reaches nobody (the counter does not change).
9. An async handler: `Publish` returns before the handler finishes (the handler waits on a `TaskCompletionSource` the
   test completes afterwards; then the handler's work is seen).
10. An async handler whose task fails: `handlerFailed` gets the original exception (same type and message), not an
    `AggregateException`.
11. An async handler with `OnMainThread` starts on the fake main thread.

### Commands and view models (`AzurLaneModManager.Mvvm`)

Use a recording `IErrorReporter` fake and a small `ViewModelBase` subclass in the test file that creates its commands
with `CreateCommand` / `CreateAsyncCommand` (and their `<T>` versions).

1. A `RelayCommand` runs its action.
2. A `RelayCommand` whose action throws does not throw; the reporter gets the exception and the command's name.
3. `CanExecute` false: `Execute` does nothing; true: it runs.
4. `RaiseCanExecuteChanged` raises `CanExecuteChanged` once.
5. A typed command (`CreateCommand<string>`) passes its parameter through with its type.
6. An `AsyncRelayCommand` that is running (its action waits on a `TaskCompletionSource`): `IsRunning` is true and
   `CanExecute` is false; executing again meanwhile does nothing (the action ran once); after completion `IsRunning` is
   false, `CanExecute` is true again, and `LastExecution` completed.
7. An async command whose action throws: `LastExecution` completes without throwing, the reporter gets the exception
   with the command's name, and the command can run again.
8. `CanExecuteChanged` is raised twice for one run: when it starts and when it ends.
9. `CreateAsyncCommand<int>` passes its parameter through (`ExecuteAsync(42)`).
10. `ObservableObject.SetProperty`: setting the same value twice raises `PropertyChanged` once; a new value raises it
    again; the event carries the property's name.
11. `ExceptionMessages`: a registered type gets its text (both the fixed-text and the built-from-the-exception `Add`);
    an unregistered type gets the fallback; a subclass of a registered type gets the fallback (exact type only);
    `Add` returns the same instance so calls chain.

### `ModDirectoryLayout` (`AzurLaneModManager.Core/Mods/ModDirectoryLayout.cs`)

1. `GetDirectoryName`: `"{name} [{first 8 hex digits of the id}]"`.
2. Each of `< > : " / \ | ? *` and a control character in the name becomes `_`.
3. A name longer than 80 characters is cut to 80; trailing dots and spaces and leading spaces are removed.
4. A name that ends up empty (`""`, `"   "`, `"..."`) becomes `mod`.
5. `GetRelativeFilePath`: `AssetBundles/live2d/x` gives `live2d/x`; `assetbundles/live2d/x` too (case-insensitive);
   backslashes become slashes; a bare `AssetBundles` stays `AssetBundles`; a path without `AssetBundles` stays as it is.
6. `GetRelativeFilePath` throws `InvalidDataException` for `..` or `.` segments (`AssetBundles/../../outside`), an empty
   segment (leading, trailing or double slash) and a segment with `:` (`C:/x`).
7. `GetPreviewExtension`: `image/png` gives `.png`, `IMAGE/JPEG` gives `.jpg`, anything else and null give `.img`.
8. `GetPreviewContentType`: `.png`, `.jpg`, `.jpeg` (any case) and anything else (`application/octet-stream`).
9. `FindPreview`: finds `preview.png` in a directory; ignores `preview.png.download`; returns null for a directory without a
   preview and for a directory that does not exist.

### `ModSearch` (`AzurLaneModManager.Core/Mods/ModSearch.cs`)

Build one mod: name `Amagi(CV) - Throne of Fallen Petals Mod`, ship `Amagi(CV)`, category `skin`, subcategory `live2d`,
description `A Live2D skin with new voice lines, Ünïcode café`, authors `Some Creator` and `Porter Name`, tags `summer`
and `bunny`, source `https://discord.example/secret-link`, one file `AssetBundles/live2d/amagi_2`. Then `Matches` on
`BuildSearchText(mod)`:

- **Matches:** empty and blank queries; a name word (`throne`); any case (`THRONE`); the ship (`amagi`); category;
  subcategory; a description word (`voice`); an author (`porter`); a tag (`bunny`); a file name (`amagi_2`); part of a
  word (`fall`); several words (`amagi bunny`), in any order, with extra spaces; accents ignored both ways (`unicode cafe`
  and `ünïcode`).
- **No match:** a missing word among others (`amagi winter`); the source link (`secret-link`); the start of the id; an
  unrelated word (`belfast`).
- A mod with only a name (`Login screen`): its search text is exactly `Login screen` (no stray spaces) and matches
  `login`.

### `AzurLaneFilePathGuard` (`AzurLaneModManager.Core/AzurLaneFiles/AzurLaneFilePathGuard.cs`)

Use root `/storage/emulated/0/Android/data/com.example.game/files`.

1. `Validate` returns the root itself and paths inside it, normalized (double slashes and a trailing slash removed).
2. `Validate` throws `AzurLaneFilePathNotAllowedException` for: a sibling that only shares the prefix
   (`.../files2/x`); a path outside; an empty string; a relative path; a path with a `\0`; a `.` or `..` segment
   anywhere (also when it would stay inside).
3. `ValidateForChange` throws for the root itself and returns paths inside it.

### `ModCatalogDatabase` first-use lock (`AzurLaneModManager.Data/ModCatalogDatabase.cs`)

Wire the catalog as the apps do: `new ServiceCollection().AddModCatalog(databasePath, recreateWhenSchemaChanges)
.BuildServiceProvider()`, then resolve `ModCatalogStore`. Dispose the provider and clear the SQLite pools at the end.

1. A brand-new database, 24 callers started at the same moment (released by one `ManualResetEventSlim`): a third call
   `GetModsAsync`, a third `CountModsAsync`, a third `UpsertModAsync` with a new mod each. All finish (hang guard) without
   an exception, the mod count equals the number of upserts, and `PRAGMA user_version` read with a separate
   `SqliteConnection` equals `ModCatalogDatabase.SchemaVersion`. Run this for 10 fresh databases (a theory or a loop).
2. The setup fails: a database file made beforehand with `CREATE TABLE Mods (Id TEXT); PRAGMA user_version = 1;`,
   opened with `recreateWhenSchemaChanges: false`. Twelve concurrent calls all get `InvalidOperationException` and none
   hangs; a later call afterwards fails the same way instead of blocking (the lock was released).
3. The same old database with `recreateWhenSchemaChanges: true`: the first call succeeds, the database is empty and has
   the current `user_version`.
4. An existing database of the current version keeps its mods when a new provider opens it (simulates an app restart).

### `ModCatalogStore` (`AzurLaneModManager.Data/ModCatalogStore.cs`)

1. `AddModAsync` stores the mod with its files; the files get the mod's id; a mod without an install state gets one
   with `NotInstalled`. `GetModAsync` returns it with files and install state.
2. `GetModsAsync` returns all mods ordered by name, with files and install state; `CountModsAsync` counts them.
3. `UpsertModAsync` with a new id adds the mod.
4. `UpsertModAsync` with an existing id: the metadata changes (name, description, tags); a file missing from the new
   version is removed; a new file is added; a file with the same id gets the new hash and length; the install state is
   left alone (set it to `Installed` first; it is still `Installed` after the upsert).
5. `RemoveModAsync` removes the mod, its files (`FindFileAsync` gives null) and its install state; an unknown id does
   nothing and does not throw.
6. `SetInstallStateAsync` changes the status of a mod; for an unknown id it throws `DbUpdateException`.
7. `FindFileAsync` finds a file by mod id and file id, and returns null for the right file id with another mod's id.
8. `FindModByNameAsync` and `ModNameExistsAsync` match the exact name. Pin today's behaviour for a name in other letter
   case (SQLite compares case-sensitively by default, so it does not match); if that fails, report it rather than
   change the test to fit.

### `ModDraftStore` (`AzurLaneModManager.Data/ModDraftStore.cs`)

1. `AddDraftAsync` stores a draft with announced files (no hash yet); the files get the draft's id; `GetDraftAsync`
   returns it; `DraftNameExistsAsync` is true for its name.
2. Drafts never show up as mods: after adding a draft, `ModCatalogStore.GetModsAsync` and `CountModsAsync` do not include
   it, and `ModCatalogStore.GetModAsync(draftId)` is null.
3. `SaveDraftFileAsync` for an announced path stores hash and length (the file is now `IsReceived`) and moves
   `LastActivityUtc` forward; saving the same path again replaces hash and length; an unannounced path returns null and
   changes nothing.
4. `GetDraftsAsync` orders by `LastActivityUtc`, most recent first (make the order explicit by saving a file to the
   older draft last, not by waiting).
5. `MarkDraftPreviewReceivedAsync` sets `PreviewReceived`.
6. `RemoveDraftAsync` removes the draft with its files; an unknown id does nothing.
7. `CommitDraftAsync` adds the mod and removes the draft with the same id in one step: afterwards `GetDraftAsync` is
   null and `ModCatalogStore.GetModAsync` returns the mod with its files and a `NotInstalled` install state.

## Out of scope

- The importer (`AzurLaneModManager.Importing`): it is being redesigned ([../importer.md](../importer.md)) and gets its
  own test task; its tests will go into `Importing/` in this project.
- The Api (its own test task follows), the DesktopApp, and every `MobileApp/*` project, including `ModInstaller`
  (a separate task: its project first has to stop depending on Android).
- Changing production code, including fixing bugs the tests find (skip the test and report it).
- Test coverage tooling, CI workflows, and performance tests.

## Done when

- `dotnet build Tests/AzurLaneModManager.Tests` succeeds with zero warnings.
- `dotnet test Tests/AzurLaneModManager.Tests` passes (skipped tests only for reported bugs), and it passes three runs in
  a row (no flaky tests).
- No test writes outside its own temporary directory, and no temporary directory is left behind after the run.
- The branch `cloud/feature/tests-core-mvvm-data` is pushed, with commit messages in the style of `CLAUDE.md`.

## Docs

- [../Backlog/automated-tests.md](../Backlog/automated-tests.md): status "In progress: the shared libraries have tests
  (`Tests/AzurLaneModManager.Tests`), the Api and `ModInstaller` follow"; under "What", list what is now covered.
- [../Backlog/README.md](../Backlog/README.md): the item's status in the Open table, same wording, shorter.
- [README.md](README.md) in this directory: this task's status becomes "Done, waiting for review".
