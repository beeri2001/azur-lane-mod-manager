# Layout follow-ups after the repository clean-up

- **Status:** To do
- **Origin:** a scan of the whole repository after the clean-up, 2026-10-08 (user: one backlog item for all of them)
- **Related:** [clean-up-the-repository-root.md](clean-up-the-repository-root.md),
  [exception-messages-shown-in-ui.md](exception-messages-shown-in-ui.md)

## What

Things in the layout that are in a place they do not belong, found after the move and the split of Core. None of them
blocks anything.

- **`ModInstallExceptionMessages` is in ModInstall**, a service project, and holds display text ("Azur Lane is not
  installed."). It is the only reason ModInstall references Mvvm. That goes against "services report facts, the view
  model decides what is shown": it belongs in the MobileApp, next to the view models that show it.
- **`StaleDirectoryInfo` and `DeleteStaleDirectoriesResult` are in Mods**, but they are not part of the mod model: they
  are the answers of the Api's `/stale-directories` endpoints, used only by the Api and its tests. They belong in
  ApiContract, next to the requests. They ended up in Mods because they were in `Core/Mods/`.
- **`MainThreadGuard` exists three times:** a public one in Ui, and `internal` copies in ShizukuAccess and Prototyping,
  each slightly different. ShizukuAccess does not reference Ui. Not decided: one shared guard (and where), or the copies
  stay.
- **The solution folders do not match the directories:** the shared projects are loose at the top of the solution (no
  "Shared" folder), and the test projects are flat in "Tests". A "Shared" folder and "Tests" > Api / MobileApp / Shared
  would make Visual Studio's tree match the disk; only the solution file changes.
- **`.github/copilot-instructions.md`** holds one rule (no abbreviations in names) that `CLAUDE.md` also has, and
  `CLAUDE.md` points to it. Remove it, or keep it if Copilot is used.
- **The MobileApp references Prototyping**, so the debug code ships in the app. Known: it goes when Prototyping is
  removed.
