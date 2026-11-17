# Cancel the import while it reads what was chosen

- **Status:** Done (2026-11-07): a Cancel beside the reading stops it, and the start shows again
- **Origin:** user, 2026-11-07, while importing real mods through the desktop app: too much was dropped by accident,
  and the reading could not be stopped
- **Related:** [../desktop-app.md](../desktop-app.md), [../importer.md](../importer.md),
  [import-several-dropped-items.md](import-several-dropped-items.md)

## What

While the import page reads what was dropped or chosen (the planner's walk and the reading of the bundles), it shows
the progress but has no way to stop it, so a large drop by mistake means waiting until the review opens and cancelling
it there.

## Notes

- `ImportPlanner.Plan` already takes a `CancellationToken` and stops with an `OperationCanceledException`;
  `ImportViewModel.ImportAsync` passed none (`_importPlanner.Plan(paths, ships, progress)` at the time).

## Done (2026-11-07)

- `ImportViewModel` passes the planner the token of a `CancellationTokenSource` per reading; `CancelReadingCommand`
  cancels it. A cancelled reading (and a plan finished just as Cancel was pressed) opens no review and shows no problem.
- The import page has Cancel at the right of the reading, lined up with the drop area's right edge (user), and
  "Cancelling…" in the place of the bundles' count once it is pressed, so the texts keep their two lines, until the
  reading has stopped (user); Cancel is dimmed and disabled meanwhile (user). `IsCancellingReading` reads the token
  source's state.
- Checked in the desktop app by the user: a large drop cancelled while its bundles were read, and an import after it.
