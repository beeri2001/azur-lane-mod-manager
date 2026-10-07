# Clean up the repository root

- **Status:** Moved (2026-10-07): all code is in `AzurLaneModManager/`, the shared projects in its `Shared/`; splitting
  Core and the open points below are still to do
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

## Later: split Core into Shared projects

The user may not want a project named "Core" any more. Core holds several separate things, each of which could become
its own Shared project (61 files, 2026-10-07):

- the domain model: `Mods/` and `Characters/` (`Mod`, `ModFile`, drafts, install state, search; 17 files)
- the Api's contract: `Requests/` with `ApiJson` and `AppIdentity` (17)
- reaching the game's files: `AzurLaneFiles/` (reader and writer interfaces, the path guard, the exceptions; 16)
- finding the Api: `Discovery/` (5)
- the event bus: `Events/` (5)
- the colours: `Theme/AppPalette` (1)

That changes namespaces and so every `using`, which is more than a move, so it is a separate step after the move
(still without other changes). Which groups become projects, and their names, are not decided.

## Still open

- `Docs/shizuku-file-commands.md`: move into `Planning/` (or the Shizuku project), so there is one place for docs?
- `Data/`: move out of the repository? The Api's data directory is already configurable (`Storage:DataDirectory` in
  the git-ignored `appsettings.Local.json`).
- `TestResults/`: keep test runs from leaving it in the root, or leave it (it is ignored)?

## Done (2026-10-07)

Moved with `git mv`, so the history follows; the ignored files (build output, `appsettings.Local.json`) moved along with
their directories. What changed besides the moves:
- the project references to the shared projects and the solution's paths to them (`Shared\`)
- `Scripts/validate-commit.ps1`: the paths of the solution and of `Tests/`
- the paths in `CLAUDE.md`, the root `README.md` and the current docs in `Planning/`; the finished task plans and the
  finished backlog items keep the paths they had when they were written

Nothing else needed changing: no code looks up a path in the repository, the `.gitignore` patterns name no paths, and
`appsettings.Local.json` points at the root's `Data/` by its full path. The build is clean and all 323 tests pass.
