# Keep the phone's install state when its catalog's schema changes

- **Status:** Open, before the first release
- **Origin:** the whole-project review, 2026-11-05; the user chose to do it before the first release, as nothing is
  released yet and every device runs the same build
- **Related:** [installed-outdated-state.md](installed-outdated-state.md),
  [fetched-resources-and-older-versions.md](fetched-resources-and-older-versions.md),
  [../domain-model.md](../domain-model.md) ("Install state")

## What

The phone's catalog database is recreated empty when a new build changes its schema (`recreateWhenSchemaChanges` in
`MauiProgram`), because it is a copy of the Api's catalog that the next sync fills again. But the same database holds
the install state (`ModInstallState` and the files each install wrote), which exists only on the phone. A recreate
forgets which mods are installed and what they wrote, while the files stay in the game.

## Open points

- Keep the install state apart from what may be recreated: a phone-only database of its own that is never recreated
  (with migrations, or refused like the Api's catalog), or real migrations for the phone's catalog.
- A database of its own lets the install types (`ModInstallState`, `InstalledModFile`, `ModInstallStatus`) move from
  the shared `Mods` project into the phone's `ModInstall` project, and `Mod` lose `InstallState`
  ([design-rule-review.md](design-rule-review.md), "Kept in a shared project, and why").
- Until then a test build that changes the schema loses the install state on the device it is installed on.
