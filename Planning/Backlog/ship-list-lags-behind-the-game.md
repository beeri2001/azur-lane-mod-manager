# The ship list lags behind the game

- **Status:** Open: the import review says what to do for now; how to get a new ship list out quickly is not decided
- **Origin:** user, 2026-10-28, from the import of real mods (a modpack with skins newer than the ship list then)
- **Related:** [ships-reference-data.md](ships-reference-data.md), [determine-ship-from-files.md](determine-ship-from-files.md)

## What

The apps know the game's ships and skins from `FetchableResources/ships.json`, which the Api fetches from the
repository. The game adds ships and skins every few weeks, and until a new `ships.json` is published the list does not
know them. A mod of such a skin then:
- gets no ship, when its ship is not in the list either; a new skin of a known ship does get its ship, as its painting
  key starts with the ship's own (see "Bundle names" in [../importer.md](../importer.md));
- is taken for a story painting, when none of its bundles belongs to a known skin: a new ship's skin looks the same as
  the painting of a story character that is no ship.

## Done

- The import review's text for a story painting (2026-10-28) says to tick "Approved" only for a real story painting,
  and to leave a new ship's skin out and import it again once the ship list has that ship.
- When the Api can no longer read a newer `ships.json` (2026-11-06), the apps say so and recommend updating, and the
  import review says that mods of newer skins are not recognized
  ([fetched-resources-and-older-versions.md](fetched-resources-and-older-versions.md)).

## Open points

- A quicker way to publish a new `ships.json` after a game update, so the lag is days, not weeks.
- Turning a story painting into a skin later, once the ship list has its ship (on the details page, or a check over
  the library after the list is updated). Not needed while leaving the mod out and importing it again works.
