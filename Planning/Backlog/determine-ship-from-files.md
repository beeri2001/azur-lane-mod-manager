# Determine a mod's ship from its files

- **Status:** Done (2026-10-27)
- **Origin:** user, 2026-10-18, while testing the import review
- **Related:** [../importer.md](../importer.md), [../desktop-app.md](../desktop-app.md),
  [ships-reference-data.md](ships-reference-data.md)

## What

The import review's "Ship or character" was a free text field, filled with the importer's guess: the part of the mod's
name before ` - `. A mod's ship is to come from the mod itself, and otherwise from a choice of the game's known ships.

## Decided (user, 2026-10-23)

- A mod stores the ids of its ships only (`ShipIds`), in place of the free-text `CharacterOrShip`.
- A skin is for exactly one ship, which the importer finds from its bundles where it can. Any other mod (a loading
  screen, a login screen) may have any number of ships, which the user chooses (to tag the ships a loading screen shows).
- A skin without a ship is a review problem the user must solve by choosing one; there is no exception when the app has
  no ships.
- The choosing is a search box with the chosen ships as removable chips: the search finds ships by their English and
  Japanese names; for a skin a choice replaces its ship, for other mods it adds one. The details page chooses the same
  way. A mod switched to a skin keeps only its first ship.

## Done (2026-10-23)

- `Mod.ShipIds` everywhere a mod's metadata goes: the mod catalog (schema 9), drafts and edits, the failed uploads
  (schema 8), the metadata file (`shipIds`, each ship once), duplicates and the Api.
- The importer gives a skin its ship from its bundles' names (`SkinShipFinder`, see [../importer.md](../importer.md));
  the name is no longer read for a ship.
- The review's `ModReviewProblem.ShipMissing` and `MoreThanOneShip`.
- Both apps show the ships' names (English, else Japanese, else "Ship 30311") on the cards and the details pages, and
  their search finds a mod by its ships' names in both languages.

## Done (2026-10-27)

- Choosing the ships in the desktop app's import review and on its details page, as decided above: `ModShipChooser`
  (what a choice, a removal and a change of category do, and which ships the search offers) and the `ShipPicker` view
  model with the same chips and search box on both pages (see [../desktop-app.md](../desktop-app.md)); since
  2026-11-15 `ModShipOrCharacterChooser` and `ShipOrCharacterPicker`, which offer the characters too.
- `ModMetadataValidator.FindShipProblem` holds the rule that a skin has exactly one ship, for the review and for the
  details page, which cannot save a skin without it.
