# Determine a mod's ship from its files

- **Status:** To do
- **Origin:** user, 2026-10-18, while testing the import review
- **Related:** [../importer.md](../importer.md), [../desktop-app.md](../desktop-app.md)

## What

The import review's "Ship or character" is a free text field for now, filled with the importer's guess: the part of the
mod's name before ` - ` ([importer.md](../importer.md), "The proposal"). That is a stand-in, not how it will work.

## Open

- Determine the ship from the mod itself, for example from the ship codes in its bundles' names (`gaoxiong_4` is
  Takao), instead of from its name.
- Most likely only for skins: other mods (loading screens, login screens) have no ship.
- Where it cannot be determined, the user chooses from a list of all known ships instead of typing. The list of the
  game's ships and their skins' painting keys is in the Api since 2026-10-23 (`GET /ships`,
  [ships-reference-data.md](ships-reference-data.md)); a skin bundle's base name is usually a painting key, so a lookup finds its
  skin and ship.
