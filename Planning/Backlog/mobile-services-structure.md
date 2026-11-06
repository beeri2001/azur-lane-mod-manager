# Group the MobileApp's Services into subdirectories, or split into projects

- **Status:** Done - split into three new projects (`ApiIntegration`, `ModSync`, `ModInstall`)
- **Origin:** user, 2026-09-27 ("group the MobileApp's services into a couple of sub-directories for cleaner structure, or maybe even add some more projects to split features")
- **Related:** [`MobileApp.ShizukuAccess`](../../AzurLaneModManager/MobileApp/AzurLaneModManager.MobileApp.ShizukuAccess) (split out before this item, like the `Prototyping` project of that time), [main-form-ui-redesign.md](main-form-ui-redesign.md)

## What

`MobileApp/AzurLaneModManager.MobileApp/Services` is one flat directory with 15 files covering unrelated things: navigation and
dialogs (`INavigationService`, `NavigationService`, `PageRegistry`, `IDialogService`, `DialogService`), discovery and sync
(`MobileApiDiscovery`, `ModSyncService`), the local mod library on disk (`LocalModStorage`), installing mods
(`ModInstaller`, `ModInstallException`), the game and Shizuku's setup form (`GameLauncher`, `IGameLauncher`,
`ShizukuFormLauncher`), the theme (`ThemeService`), and error reporting (`AndroidErrorReporter`). It will keep growing (mod
groups, the details form, more of the install feature).

## Options

- **Subdirectories inside `Services`**, grouped by what they are about (for example `Navigation/`, `Sync/`, `Install/`,
  `Theme/`). Cheap, no project reference changes, easy to do incrementally.
- **More projects**, the way `AzurLaneModManager.MobileApp.ShizukuAccess` already split the Shizuku binding and file access
  out. A candidate: an install/library project (`ModInstaller`, `LocalModStorage`, the mod-library layout) that does not need
  MAUI, similar to how `ShizukuAccess` is net10.0-android but conceptually separate. Bigger change, real project references,
  worth doing only where a piece is genuinely reusable or independently testable.

Not decided which; both are reasonable, and they are not mutually exclusive (subdirectories now, a project split later if a
piece grows enough to earn one).

## Direction (2026-09-27)

The user prefers moving isolated features into their own projects over subdirectories, following the existing
`AzurLaneModManager.MobileApp.<Feature>` naming (`ShizukuAccess`, `Prototyping`). A new project does not need to be
consumable by other projects up front - if that need shows up later, move it then rather than designing for it now.

## Done so far: `Prototyping` was not actually isolated (2026-09-27)

Before planning which pieces are "isolated" enough to become their own project, checked whether the existing
`AzurLaneModManager.MobileApp.Prototyping` project (debug/scratch tools) really is - the user's hard requirement is
that the solution keeps working if `Prototyping` is deleted, since it's meant to be throwaway. It was not: real
(non-debug) code depended on it in three places, all fixed on branch `fix/prototyping-not-a-hard-dependency`:

- `ModInstaller` and `MauiProgram`'s real `IAzurLaneFileReader`/`IAzurLaneFileWriter` registration used
  `FileScanningConstants.GameFilesPath`/`AssetBundlesPath` from `Prototyping`. Moved the load-bearing parts (only
  `GameFilesPath` and `AssetBundlesPath` - the only two ever referenced outside `Prototyping`) to a new
  `AzurLaneModManager.Core/AzurLaneFiles/AzurLaneGamePaths.cs`, next to the existing `AzurLaneGame.PackageName`.
  Everything else in `FileScanningConstants` (`BundleDirectories`, `MinimumBundleSize`, and the private path pieces)
  stayed in `Prototyping`, since nothing outside it used them.
- `ThemeService.cs` had a stray `using AzurLaneModManager.MobileApp.Prototyping;` - not actually load-bearing
  (`MainThreadGuard` resolves to the MobileApp-root one via C#'s enclosing-namespace lookup, the same way
  `ModListViewModel` already used it unqualified). Removed.
- `MainViewModel` (the real home page) navigated straight to `Prototyping`'s `DebugPage` via a "Debug tools" button.
  Removed the button (`MainPage.xaml`), the command, and the `DebugPage`/`Prototyping` reference from `MainViewModel`
  entirely - the user decided it can simply go, rather than keeping some conditional/optional entry point.

`MauiProgram.cs` still references `Prototyping` (registering `FileScanner` and the debug services), which is fine -
that is the intended, deliberate wiring point, not an accidental leak.

## Done: the project split (2026-09-29)

Three new projects, alongside the existing `ShizukuAccess`/`Prototyping`:

- **`AzurLaneModManager.MobileApp.ApiIntegration`** (net10.0-android, `UseMauiEssentials=true` + an explicit
  `Microsoft.Maui.Essentials` package reference - `UseMauiEssentials` alone no longer pulls in the package since
  .NET 8): `MobileApiDiscovery` and `ApiDiscoveryStateChanged`. Kept separate from `ModSync` since discovery is
  more general and other Api-using features may want it later, per the user's request. (2026-10-07: the discovery
  types `DiscoveredApi`, `ApiDiscoveryState` and `ApiDiscoveryStateChanged` moved to `AzurLaneModManager.Core.Discovery`,
  with an `IApiDiscovery` interface that `MobileApiDiscovery` implements, so `ModSync` no longer references this
  project; see [../Tasks/tests-mod-sync.md](../Tasks/tests-mod-sync.md).)
- **`AzurLaneModManager.MobileApp.ModSync`** (net10.0-android, references `ApiIntegration` and `ModInstall`):
  `ModSyncService` and `SyncStateChanged`. Needs `ModInstall` for `LocalModStorage` (sync writes downloaded files
  there and deletes a removed mod's directory). Later (2026-10-07) it became plain `net10.0` too, for the tests: it
  no longer logs, and the app gives it its `HttpClient`.
- **`AzurLaneModManager.MobileApp.ModInstall`** (net10.0-android, `UseMauiEssentials=true`; not plain net10.0 as
  first planned - `LocalModStorage` needs `Microsoft.Maui.Storage.FileSystem.AppDataDirectory`, which is not
  available outside an Android/MAUI target): `ModInstaller`, `LocalModStorage`, `ModInstallActivity`,
  `ModInstallExceptionMessages`, `IGameLauncher`, `ModInstallStateChanged`, `ModInstallProgressChanged`, and all
  7 exception types (now under an `Exceptions/` subdirectory of this project, not the main app).
  Later (2026-10-06) it became plain `net10.0` after all, for the tests: `LocalModStorage` became an
  instance service, which the app gives its directory (`FileSystem.AppDataDirectory/ModLibrary`).
- **`ModCatalogChanged`** moved from `MobileApp/Events` into `AzurLaneModManager.Core/Events` - it is the one
  event genuinely shared between `ModSync` (publishes it) and `ModInstall` (subscribes, to forget removed mods'
  gates), and putting it in Core avoids a circular reference between those two projects.
- Stayed in the main app's `Services` directory (cross-cutting app plumbing, not an isolated feature):
  `INavigationService`/`NavigationService`/`PageRegistry`, `IDialogService`/`DialogService`, `ThemeService`,
  `AndroidErrorReporter`, `ShizukuFormLauncher`, and `GameLauncher` (the Android implementation of the now-moved
  `IGameLauncher`, same split as Shizuku's file reader/writer against their portable interfaces).
  Later (2026-10-06) the navigation, dialog and theme services moved again, into the shared `AzurLaneModManager.Ui`
  library, so the desktop app can use them too.

Verified with a full solution build (`dotnet build AzurLaneModManager.sln`, all 12 projects) and a plain rebuild
after temporarily reviewing the dependency graph - no circular project references, no leftover reference to the
old `MobileApp.Services`/`Events`/`Exceptions` locations for anything that moved.
