# Show "Installed - outdated" for a mod that changed after its install

- **Status:** Done (2026-10-22)
- **Origin:** user, 2026-10-16, when editing mods on the Api was designed ("For the mobile app, we will need a new state:
  'installed - outdated'")
- **Related:** [install-mods-on-the-phone.md](install-mods-on-the-phone.md), [import-and-remove-through-the-api.md](import-and-remove-through-the-api.md),
  [../api.md](../api.md) ("Editing a mod"), [../domain-model.md](../domain-model.md) ("Install state")

## What

Since 2026-10-16 a mod's files and preview can be changed on the Api (an edit raises its `Revision`). The phone's sync
already brings its own copy of the mod up to date: it renames the mod's directory, downloads the files that changed or
are new, and deletes the ones that are gone. But when the mod was installed, the game still has the old files until the
mod is installed again.

Such a mod gets a state of its own on its card and details page: "Installed - outdated", with installing it again as the
way out.

## Decided (user, 2026-10-22)

- The phone knows by the files' hashes: the install state keeps the files the install wrote, and the mod is outdated
  when they differ from its current files. An edit of only the details is not outdated.
- It is not "No longer applied": that one means the game replaced the mod's files; here the game still has the mod, in
  its earlier version.
- The record is kept in the catalog database (schema version 7), which the Api shares: an Api's catalog of version 6 is
  refused and has to be imported again (or upgraded by adding the one table).
- A tap on the card updates the mod (installs it again); the details page has "Update" with "Uninstall" next to it.
- Not a problem, so light blue (`AppColors.StatusAvailable`), as a newer version of the suite.

## Done

- `InstalledModFile` (path, hash, length) on `ModInstallState.Files`, with `ModInstallState.IsOutdatedFor`; the
  catalog store keeps it (`ModCatalogStore.SetInstallStateAsync` with the files), and clears it when a mod is no longer
  installed.
- `ModInstaller` records what may be in the game before it writes (the earlier version's files and the new ones), takes
  out the files an edit removed, and records exactly the new files when the install is done. The library's check, an
  uninstall and the conflict check go by the recorded files, so an edit since is neither taken for a game update nor
  leaves files behind. A failed install over an earlier version also deletes that version's files: it is no longer on the
  phone to put back.
- The phone shows `ModListStatus.InstalledOutdated` on the card and the details page.
- Tests: `OutdatedInstallTests`. Checked on MuMu (2026-10-22): an installed mod edited on the Api showed "Installed -
  outdated" after a sync; "Update" wrote the new file, removed the dropped one and showed "Installed"; "Uninstall" took
  the rest out.
