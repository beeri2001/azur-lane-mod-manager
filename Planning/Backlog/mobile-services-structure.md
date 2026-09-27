# Group the MobileApp's Services into subfolders, or split into projects

- **Status:** Idea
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
