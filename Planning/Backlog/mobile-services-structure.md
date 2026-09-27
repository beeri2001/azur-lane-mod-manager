# Group the MobileApp's Services into subfolders, or split into projects

- **Status:** In progress - direction decided (project split, not subfolders), a prerequisite fixed, the split itself not done
- **Origin:** user, 2026-09-27 ("group the MobileApp's services into a couple of sub-directories for cleaner structure, or maybe even add some more projects to split features")
- **Related:** [shizuku-file-access-plan.md](../../MobileApp) (the `ShizukuAccess` and `Prototyping` projects already split out), [main-form-ui-redesign.md](main-form-ui-redesign.md)

## What

`MobileApp/AzurLaneModManager.MobileApp/Services` is one flat folder with 15 files covering unrelated things: navigation and
dialogs (`INavigationService`, `NavigationService`, `PageRegistry`, `IDialogService`, `DialogService`), discovery and sync
(`ApiDiscoveryService`, `ModSyncService`), the local mod library on disk (`LocalModStorage`), installing mods
(`ModInstaller`, `ModInstallException`), the game and Shizuku's setup form (`GameLauncher`, `IGameLauncher`,
`ShizukuFormLauncher`), the theme (`ThemeService`), and error reporting (`AndroidErrorReporter`). It will keep growing (mod
groups, the details form, more of the install feature).

## Options

- **Subfolders inside `Services`**, grouped by what they are about (for example `Navigation/`, `Sync/`, `Install/`,
  `Theme/`). Cheap, no project reference changes, easy to do incrementally.
- **More projects**, the way `AzurLaneModManager.MobileApp.ShizukuAccess` already split the Shizuku binding and file access
  out. A candidate: an install/library project (`ModInstaller`, `LocalModStorage`, the mod-library layout) that does not need
  MAUI, similar to how `ShizukuAccess` is net10.0-android but conceptually separate. Bigger change, real project references,
  worth doing only where a piece is genuinely reusable or independently testable.

Not decided which; both are reasonable, and they are not mutually exclusive (subfolders now, a project split later if a
piece grows enough to earn one).

## Direction (2026-09-27)

The user prefers moving isolated features into their own projects over subfolders, following the existing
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

## Still open

The actual project split(s) - which pieces of `Services` earn their own project - is not decided yet; the
investigation above was a prerequisite, not the split itself.
