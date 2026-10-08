# Clean up the repository root

- **Status:** Done (2026-10-08): all code is in `AzurLaneModManager/`, the shared projects in its `Shared/`, Core is
  split into feature projects, and the test projects are grouped like the code
- **Origin:** user, 2026-10-07 ("there is a bit too much going on in the root right now")
- **Related:** [mobile-services-structure.md](mobile-services-structure.md)

## What

Before the move, the root held 21 tracked entries, a mix of apps, shared libraries, docs, data and tooling:

- Apps, each a directory of projects: `Api/`, `DesktopApp/`, `MobileApp/`.
- Six shared libraries, each directly in the root: `AzurLaneModManager.Core`, `.Data`, `.Importing`, `.Mvvm`,
  `.Progress`, `.Ui`.
- Tests: `Tests/`.
- Docs in two places: `Planning/` (design docs, backlog, tasks) and `Docs/` (one file, `shizuku-file-commands.md`).
- `Data/`: the Api's local data directory on the user's PC, everything in it ignored except its own `.gitignore`.
- Tooling: `Scripts/`, `.claude/`, `.github/`.
- Files: `AzurLaneModManager.sln`, `Directory.Build.props`, `global.json`, `.editorconfig`, `.gitignore`, `CLAUDE.md`,
  `README.md`.
- Not tracked, but visible: `TestResults/` (ignored test output) and `.vs/`.

## Decided (user, 2026-10-07)

All code moves into one directory, `AzurLaneModManager/`, with the shared projects in a `Shared/` directory:

```
[root]/
  AzurLaneModManager/
    AzurLaneModManager.sln
    Directory.Build.props      (it must sit above every project)
    Api/
    DesktopApp/
    MobileApp/
    Shared/                    AzurLaneModManager.Core, .Data, .Importing, .Mvvm, .Progress, .Ui
    Tests/
  Planning/  Docs/  Scripts/  .claude/  .github/
  CLAUDE.md  README.md  .editorconfig  .gitignore  global.json
```

`global.json` can stay in the root: `dotnet` looks for it in every parent directory. When: after
`feature/progress-service` is merged, on its own branch, so the move does not mix with feature work.

**Only file moves** (user): the move changes nothing but where files are, and the paths that point at them (project
references, the `.sln`, scripts, docs). No bug fixes, no renames, no other improvements, even when one is noticed on
the way; those become backlog items. The projects keep their names and namespaces.

## Split Core into feature projects (done 2026-10-07)

"Core" said nothing about what was in it (user): it was shared functionality between the apps, just like the features
that already had their own projects. It held several separate things (61 files), each used by a different set of
projects, so each became a Shared project named after what it is (decided with the user):

- **`AzurLaneModManager.Mods`**: the mod model, `Mods/` and `Characters/` (`Mod`, `ModFile`, drafts, install state,
  search). It is the contract of what a mod is: no EF, no database, so the importer (and the DesktopApp) use it
  without the database.
- **`AzurLaneModManager.Mods.Data`**: the former `AzurLaneModManager.Data`, renamed: the database of exactly those
  classes (the DbContext, the configurations, `ModCatalogStore`, `ModDraftStore`), the services that give access to the
  data. The user noted it belongs with the model; it stays a project of its own so the model does not bring EF Core and
  SQLite to every project that uses it, and the name shows they go together.
- **`AzurLaneModManager.AzurLaneFiles`**: information about the game's files (its paths and known directories, the
  reader and writer interfaces, the path guard, the exceptions). The access itself is ShizukuAccess.
- **`AzurLaneModManager.Events`**: the event bus only (`AppEvent`, `IEventBus`, `EventBus`, `EventDelivery`). **The
  events themselves belong to the feature they are about** (user), not to the bus: `ModCatalogChanged` moved to Mods,
  like `ProgressChanged` is in Progress and `SyncStateChanged` in ModSync.
- **`AzurLaneModManager.ApiContract`**: what was left of Core, renamed: the requests, `ApiJson`, `AppIdentity` and the
  discovery, what the Api and the apps agree on.
- `AppPalette` moved into Ui, its only user, rather than a project of its own.

Each step was one commit that builds and passes all tests, and changed nothing but the place, the namespaces and the
references; each project now references only what it uses (Progress, for example, only Events). The tests split along:
`Core.Tests` became `Events.Tests`, `Mods.Tests` and `AzurLaneFiles.Tests`, and `Data.Tests` became `Mods.Data.Tests`.

## Test projects grouped like the code (done 2026-10-08)

The user asked for the test projects to be grouped the way the code is: `Tests/Api/`, `Tests/MobileApp/` and
`Tests/Shared/`, each project directory keeping its full name (`Tests/Api/AzurLaneModManager.Api.Tests`). The helpers for
all tests (`AzurLaneModManager.Tests.Support`) stay directly in `Tests/`; `AzurLaneModManager.Api.Tests.Support` starts
the Api in-process, so it is in `Tests/Api/`. Only the directories moved: the project files, assemblies and namespaces
are unchanged, and the solution and the project references point at the new places.

## The other open points (decided by the user, 2026-10-07)

- `Docs/` stays: it will hold actual documentation (setup, the solution explained, files to link to on GitHub).
- `Data/` stays as it is for now.
- `TestResults/` is not tracked, so it is left alone.
- **`.gitignore` split (2026-10-08):** the Visual Studio template moved next to the solution
  (`AzurLaneModManager/.gitignore`, which also ignores `appsettings.Local.json`); the root keeps a short one for what
  tools leave there (`.vs/`, `TestResults/`, `.vscode/`). Git ignores exactly the same files as before.
- **`global.json` stays in the root:** `dotnet` looks for it from the directory a command runs in, upwards, so in
  `AzurLaneModManager/` it would be missed by everything run from the root (`validate-commit.ps1`, the commands in the
  docs), and `dotnet test` would fall back to VSTest.

## Done (2026-10-07)

Moved with `git mv`, so the history follows; the ignored files (build output, `appsettings.Local.json`) moved along with
their directories. What changed besides the moves:
- the project references to the shared projects and the solution's paths to them (`Shared\`)
- `Scripts/validate-commit.ps1`: the paths of the solution and of `Tests/`
- the paths in `CLAUDE.md`, the root `README.md` and the current docs in `Planning/`; the finished task plans and the
  finished backlog items keep the paths they had when they were written

Nothing else needed changing: no code looks up a path in the repository, the `.gitignore` patterns name no paths, and
`appsettings.Local.json` points at the root's `Data/` by its full path. The build is clean and all 323 tests pass.
