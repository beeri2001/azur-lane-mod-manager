# Automated tests in the repository

- **Status:** Done (2026-10-07): the shared libraries, the Api, the new importer, `ModInstaller` and the sync
  (`ModSyncService`) have tests; the device runs (the UI, discovery) stay scripts outside the repository
- **Origin:** user, 2026-09-25 ("remind me about the tests, just put it in the backlog")
- **Task plans:** [Tests for Core, Mvvm and Data](../Tasks/tests-core-mvvm-data.md),
  [Integration tests for the Api](../Tasks/tests-api.md), [Tests for the new importer](../Tasks/importer-tests.md),
  [Tests for the phone's sync](../Tasks/tests-mod-sync.md)

## What

Each project under test has its own xUnit v3 test project in `AzurLaneModManager/Tests/`, named after it with `.Tests`
added (split out of one shared `AzurLaneModManager.Tests` on 2026-10-07), and grouped like the code: `Api/`,
`MobileApp/` and `Shared/`, with the helpers for all tests (`AzurLaneModManager.Tests.Support`) directly in `Tests/`:

- `AzurLaneModManager.Events.Tests`: `EventBus` (delivery, exact-type dispatch, disposal, a throwing handler,
  main-thread delivery, concurrency, async handlers).
- `AzurLaneModManager.Mods.Tests`: `ModDirectoryLayout`, `ModSearch`.
- `AzurLaneModManager.AzurLaneFiles.Tests`: `AzurLaneFilePathGuard`.
  (These three were `AzurLaneModManager.Core.Tests` until Core was split, 2026-10-07.)
- `AzurLaneModManager.Mvvm.Tests`: `RelayCommand`, `AsyncRelayCommand`, `ObservableObject.SetProperty`,
  `ExceptionMessages`.
- `AzurLaneModManager.Mods.Data.Tests`: the catalog database's first-use initialization lock, `ModCatalogStore`,
  `ModDraftStore`. They found a bug in `UpsertModAsync` (adding a new file to an existing mod), since fixed:
  [upsert-mod-new-file-bug.md](upsert-mod-new-file-bug.md).
- `AzurLaneModManager.Importing.Tests`, `AzurLaneModManager.MobileApp.ModInstall.Tests` and
  `AzurLaneModManager.MobileApp.ModSync.Tests`, below.

The helpers more than one test project needs live in the class library `AzurLaneModManager.Tests.Support`
(namespace `AzurLaneModManager.Tests.Support`): `TemporaryDirectory` (one directory per test, grouped in the system temp
directory under the test assembly's name), `ModCatalogFixture` (a catalog database in its own temporary directory) and
`CatalogConnectionPool` (clears only that database's pool). The ones for running the Api in-process are in
`AzurLaneModManager.Api.Tests.Support` (namespace `AzurLaneModManager.Api.Tests.Support`): `ApiTestHost` and
`TestMod`. Helpers only one project uses stay in that project's `Support/` directory.

`AzurLaneModManager.Api.Tests` runs the real Api in-process (`WebApplicationFactory`) over a temporary data
directory and checks its endpoints over HTTP: the draft flow, reading and deleting mods, a restart and the stale
directories (see [api-draft-tests.md](api-draft-tests.md)). The storage paths are set through environment variables,
which win over `appsettings.Local.json`, and every test host refuses to run when its storage is not inside the test's
own directory.

Run them with `dotnet test --project AzurLaneModManager/Tests/<Api, MobileApp or Shared>/<project>`. `global.json` makes `dotnet test` use
Microsoft.Testing.Platform, so a solution is passed as `--solution`. `Scripts/validate-commit.ps1` runs all of them for
every commit it validates, and fails when a test is skipped for anything but a known bug with a backlog item (see
`CLAUDE.md`, "Tests and data").

The new importer's tests are written (2026-10-02, now `AzurLaneModManager.Importing.Tests`, one class per group of
scenarios in [../importer.md](../importer.md)); they pass since the importer was built (2026-10-04,
[importer-format-detection.md](importer-format-detection.md)).

`ModInstaller` is covered since 2026-10-06 (now `AzurLaneModManager.MobileApp.ModInstall.Tests`, 51 tests). To make that
possible, the ModInstall project is plain `net10.0` now: the phone's copy of the mods is `LocalModStorage` (a
static class until 2026-10-06, now an instance service), which gets its directory from the app (`FileSystem.AppDataDirectory/ModLibrary`) and a
temporary directory in the tests. The tests run the real installer over a real catalog database, with the game's files
(`FakeGameFileSystem`, in memory, with failures, changes behind the installer's back and held writes), the process check
and the launcher faked:
- install: every file written and checked, `Installing` while it writes, the three refusals (game not installed, game
  running, not fully on the phone), a hash mismatch, a failed write and a cancelled install cleaned up, a failed clean-up
  as `BrokenInstall`, and installing again after that
- uninstall: idempotent, a failed delete as `BrokenInstall` that can be repeated, the refusals
- conflicts: which installed mods conflict, refused without permission, replaced with it, a replace whose uninstall fails
- concurrency (ordered with held writes, no delays): two mods at once, the same mod's operations taking turns or refused
  as busy, a removed mod's gate forgotten, two replace-installs of the same mods, a mod being uninstalled as a conflict
- `VerifyInstalledAsync`: intact, replaced, same size with other content, gone, left `Installing`/`Uninstalling`, being
  installed right now, not checked while the game is not installed, every chip hidden first, unreachable files, several
  mods checked at once (since 2026-11-17)
- `LocalModStorage`. The display texts of the install exceptions (`ModInstallExceptionMessages`) had tests here
  too, until the texts moved into the MobileApp on 2026-10-08, where a plain `net10.0` test project cannot reach them

Writing them found a race between two replace-installs, since fixed, see
[modinstaller-conflict-race.md](modinstaller-conflict-race.md). Checked on MuMu afterwards: a real background mod
installed (byte for byte, written by Shizuku as root) and uninstalled from its card.

The sync is covered since 2026-10-07 (`AzurLaneModManager.MobileApp.ModSync.Tests`, 25 tests,
[task plan](../Tasks/tests-mod-sync.md)). The ModSync project became plain `net10.0` for it: discovery is reached through
`IApiDiscovery` (now in `AzurLaneModManager.ApiSearch`), the app gives the sync its `HttpClient`, and the sync reports
facts (`ModSyncStatus`) instead of text. The tests run the real `ModSyncService` against the real Api in-process
(`ApiTestHost`), with the phone's catalog and its copy of the mods in temporary directories, discovery faked, and a
`FaultInjectingHandler` between the two that breaks the requests a test names (an error status, an unreachable Api as
Windows or Android reports it, changed bytes, a cut-off download, a held request, a changed mod list):
- a normal sync: the first sync (catalog, files and previews, every mod reported as added), a sync without changes, the
  progress, a sync started by discovery
- changes on the Api: a mod added, removed, changed (only its changed file downloaded) or renamed (its directory moves,
  nothing downloaded), a preview changed or removed
- files changed on the phone: deleted by hand, or with the wrong size
- failures: a 404, a wrong hash and a cut-off download each cost only that file and the next sync completes it; an
  unreachable Api, an error status and no Api found leave the phone as it was; a mod with a path that leaves its
  directory is skipped, the others sync, and nothing is written outside (see
  [sync-checks-the-answer-first.md](sync-checks-the-answer-first.md))
- only one sync at a time

Checked on MuMu afterwards with the 6-mod test catalog: a first sync and one without changes, the library, and a sync
with the Api stopped. That check found that Android reports an unreachable Api as a `WebException`, which the sync
then reported as unexpected; fixed, with tests for both platforms.

## Plan

Add test projects (xUnit, in the solution) and move the throwaway checks into them:

- the event bus: delivery, unsubscribing, exact types, a throwing handler, main-thread delivery, async handlers,
  concurrency
- the commands and `ViewModelBase` in `AzurLaneModManager.Mvvm`
- the catalog store's first-use lock: many callers on a new database, and a failing setup
- `ModDirectoryLayout`: path rules such as `..` and the removed `AssetBundles` level
- the Api's `remove` order
- the Api's draft endpoints: 62 checks and a restart run, described in [api-draft-tests.md](api-draft-tests.md)

## What does not convert

The device runs (MuMu, the phone: discovery, the UI click-through) need Android, so they stay outside the repo as
scripts for now; decide later whether to keep them in the repo (for example a `Testing/` directory with a README). The
sync suite's cases became xUnit tests on 2026-10-07, once the ModSync project was made platform-neutral (above).

## `ModInstaller` (install/uninstall) manual coverage, 2026-09-26/27 - candidates for this plan

Built and exercised while building the install feature ([install-mods-on-the-phone.md](install-mods-on-the-phone.md)),
none of it committed as tests. Scripts live only in the session scratchpad. Grouped by what would actually convert:

**Would convert to xUnit against a real `ModCatalogStore` + a faked `IAzurLaneFileReader`/`IAzurLaneFileWriter`**
(`ModInstaller` only depends on those two interfaces, the store, and the event bus - no Android/Shizuku type in its own
logic, so it does not need a device):
- Install writes every file and verifies its hash back; a failed write cleans up what it wrote and the mod returns to
  its previous status (or Broken install if even that fails).
- Uninstall deletes every file (idempotent); a failure mid-way leaves Broken install and can be repeated.
- A mod that is not fully synced refuses to install (`EnsureFilesAreOnThePhone`).
- Installing a mod that overlaps an already-installed one: refused unless `replaceConflicts`; with it, the conflicting
  mod is uninstalled first and its state rolled back if the new install then fails.
- `VerifyInstalledAsync`: an installed mod whose file changed size/hash becomes `NoLongerApplied`; a mod actually
  `Installing`/`Uninstalling` is left alone; one stuck in that status with nothing running (simulated: its gate never
  taken) becomes `BrokenInstall`.
- Per-mod locking: two different mods' `InstallAsync`/`UninstallAsync` run concurrently without blocking each other;
  the same mod's two concurrent calls serialize, and the second either waits or times out
  (`ModInstallException`) - a `SemaphoreSlim`-based fake or a real short timeout constant makes this fast to test.
  A replace-install's multi-id lock (target + every conflict, sorted) never deadlocks against another install that
  needs an overlapping set - this is the one most worth a dedicated concurrency test, since it is exactly what the
  2026-09-27 redesign was for.
- `ForgetRemovedMods`: a `ModCatalogChanged` event with a mod in `RemovedMods` drops that mod's entry from the gate
  dictionary (a held gate is unaffected, only forgotten mods with no gate are pruned).

**Needs a real device (MuMu first) - stays a script for now:**
- Full click-through suite (`install-device-test.sh`, 46 checks after the WAL fix): one-tap install/uninstall with no
  popup; installing while another independent mod is mid-install (watch `Installing`/`Uninstalling` show on the card);
  the overlap flow through the mod-details page ("replaces the same game files as..." -> "Replace 'X' and install");
  a game-changed file turning an installed mod into `No longer applied` and letting one tap reinstall it; a
  not-fully-synced mod refusing installation with the right message and no replace offered; the small "i" button
  opening details from any state; the `Installing`/`Uninstalling` card states actually appearing mid-write for a
  150-file mod.
- Real concurrency proof: two different 100-file mods tapped back to back both show `Installing` at the same time (per-
  card `AsyncRelayCommand`s, not the shared one); triple-tapping the same card produces exactly one install, no crash,
  no stray `ModInstallException` from a blocked second attempt.
- The SQLite `WAL`/busy-timeout fix itself: only reproduced live on MuMu (an install and `VerifyInstalledAsync` writing
  at the same time hit `SQLite Error 5: database is locked` before the fix); an off-device console repro
  (`catalog-stress-test`, hammering `ModCatalogStore` concurrently) never reproduced it even with the timeout forced to
  0 - the collision window is too small on a fast local SSD. A future test for this needs either the real device or a
  way to force the collision (an artificial delay inside a transaction) rather than relying on timing luck.
- Real-bundle end-to-end (not just scratch files): two real imported mods (a live2d skin, a login-screen background)
  installed and uninstalled through the app's own UI on MuMu, verified byte-for-byte on-device (`adb sha256sum`,
  `root`-owned confirming Shizuku wrote them) and confirmed visually correct in-game by the user; the game's own
  auto-repair restoring the genuine file afterward.
