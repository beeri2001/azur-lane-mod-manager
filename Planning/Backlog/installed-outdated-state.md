# Show "Installed - outdated" for a mod that changed after its install

- **Status:** To do (mobile app)
- **Origin:** user, 2026-10-16, when editing mods on the Api was designed ("For the mobile app, we will need a new state:
  'installed - outdated'")
- **Related:** [install-mods-on-the-phone.md](install-mods-on-the-phone.md), [import-and-remove-through-the-api.md](import-and-remove-through-the-api.md),
  [../api.md](../api.md) ("Editing a mod")

## What

Since 2026-10-16 a mod's files and preview can be changed on the Api (an edit raises its `Revision`). The phone's sync
already brings its own copy of the mod up to date: it renames the mod's directory, downloads the files that changed or
are new, and deletes the ones that are gone. But when the mod was installed, the game still has the old files until the
mod is installed again.

Such a mod gets a state of its own on its card and details page: "Installed - outdated", with installing it again as the
way out.

## Open

- How the phone knows: for example, the revision (or the files' hashes) that were installed, kept with the install
  state, compared with the mod's current one.
- Whether an edit that changed only the details (no files) counts as outdated; it should not, since the game's files are
  the same.
- What installing again does with the files the edit removed: they are no longer part of the mod, but the old install
  wrote them.
