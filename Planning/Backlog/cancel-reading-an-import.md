# Cancel the import while it reads what was chosen

- **Status:** Open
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
  `ImportViewModel.ImportAsync` passes none (`_importPlanner.Plan(paths, ships, progress)`).
- Left: a Cancel button on the reading's progress, the token from it, and the page back to its start when it is
  cancelled, without an error.
