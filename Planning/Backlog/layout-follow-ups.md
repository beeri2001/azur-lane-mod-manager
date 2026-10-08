# Layout follow-ups after the repository clean-up

- **Status:** Done (2026-10-08): every point below is done, or moved to its own item
- **Origin:** a scan of the whole repository after the clean-up, 2026-10-08 (user: one backlog item for all of them)
- **Related:** [clean-up-the-repository-root.md](clean-up-the-repository-root.md),
  [exception-messages-shown-in-ui.md](exception-messages-shown-in-ui.md)

## What

Things in the layout that are in a place they do not belong, found after the move and the split of Core. None of them
blocks anything.

- **`ModInstallExceptionMessages` is in ModInstall**, a service project, and holds display text ("Azur Lane is not
  installed."). It is the only reason ModInstall references Mvvm. That goes against "services report facts, the view
  model decides what is shown": it belongs in the MobileApp, next to the view models that show it.
  **Done (2026-10-08):** moved to the MobileApp's `ViewModels/`; ModInstall no longer references Mvvm. Its 3 tests were
  removed (user): a plain `net10.0` test project cannot reference the Android app. The generic `ExceptionMessages` stays
  tested in Mvvm.
- **`StaleDirectoryInfo` and `DeleteStaleDirectoriesResult` are in Mods**, but they are not part of the mod model: they
  are the answers of the Api's `/stale-directories` endpoints, used only by the Api and its tests. They belong in
  ApiContract, next to the requests. They ended up in Mods because they were in `Core/Mods/`.
  **Done (2026-10-08):** moved to ApiContract's root (namespace `AzurLaneModManager.ApiContract`), next to `ApiJson`.
- **`MainThreadGuard` exists three times:** a public one in Ui, and `internal` copies in ShizukuAccess and Prototyping,
  each slightly different. ShizukuAccess does not reference Ui. **Decided (user, 2026-10-08):** Prototyping (a full
  MAUI project) uses Ui's guard; ShizukuAccess keeps its own copy, since it only uses MAUI Essentials and referencing Ui
  would bring MAUI Controls into it for a three-line method. **Done (2026-10-08):** Prototyping references Ui and its
  copy is gone; two guards remain.
- **The solution folders do not match the directories:** the shared projects are loose at the top of the solution (no
  "Shared" folder), and the test projects are flat in "Tests". A "Shared" folder and "Tests" > Api / MobileApp / Shared
  would make Visual Studio's tree match the disk; only the solution file changes. **Done (2026-10-08):** the solution
  has a "Shared" folder and "Tests" > Api / MobileApp / Shared, with `AzurLaneModManager.Tests.Support` directly in
  "Tests"; the projects keep their ids.
- **`.github/copilot-instructions.md`** holds one rule (no abbreviations in names) that `CLAUDE.md` also has, and
  `CLAUDE.md` points to it. **Decided (user, 2026-10-08):** remove it. **Done (2026-10-08):** removed, with the
  pointer in `CLAUDE.md`.
- **The MobileApp references Prototyping**, so the debug code ships in the app. **Decided (user, 2026-10-08):** not a
  layout problem (it means taking the debug services out of `MauiProgram` and deciding what of Prototyping is worth
  keeping), so it moves to a backlog item of its own:
  [prototyping-out-of-the-app.md](prototyping-out-of-the-app.md).
