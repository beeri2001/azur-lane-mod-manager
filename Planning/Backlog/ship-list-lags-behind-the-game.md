# The ship list lags behind the game

- **Status:** Open: the import review says what to do for now; the list is published by hand after a game update (2026-11-16), and publishing it automatically is an idea
- **Origin:** user, 2026-10-28, from the import of real mods (a modpack with skins newer than the ship list then)
- **Related:** [ships-reference-data.md](ships-reference-data.md), [determine-ship-from-files.md](determine-ship-from-files.md)

## What

The apps know the game's ships and skins from `FetchableResources/ships.json`, which the Api fetches from the
repository. The game adds ships and skins every few weeks, and until a new `ships.json` is published the list does not
know them. A mod of such a skin then:
- gets no ship, when its ship is not in the list either; a new skin of a known ship does get its ship, as its painting
  key starts with the ship's own (see "Bundle names" in [../importer.md](../importer.md));
- is taken for a character painting (a story painting until 2026-11-15), when none of its bundles belongs to a known
  skin: a new ship's skin looks the same as the painting of a character that is not a ship and that the suite does not know.

## Done

- The import review's text for a character painting (2026-10-28) says the mod is taken as one because no ship has a
  skin by its name, and to leave a new ship's skin out and import it again once the ship list has that ship.
- When the Api can no longer read a newer `ships.json` (2026-11-06), the apps say so and recommend updating, and the
  import review says that mods of newer skins are not recognized
  ([fetched-resources-and-older-versions.md](fetched-resources-and-older-versions.md)).
- An import has the mod server fetch the newest lists first (2026-12-24), instead of using lists up to six hours old
  ([import-checks-character-list.md](import-checks-character-list.md)).

## Open points

- A quicker way to publish a new `ships.json` after a game update, so the lag is days, not weeks.<br>
  The data a new list is built from follows the game within the hour: after the EN maintenance of 2026-11-12 it had the
  new ships 25 minutes after the game was back.
  The lag is in publishing: building the list, committing it and moving the `fetchable-resources` tag. A mod server
  fetches it within six hours, and before the next import.<br>
  New ships and skins come with the EN maintenance, almost always on a Thursday between about 12:00 and 15:30 UTC, every
  one to three weeks.
  For now the list is built and published by hand after an update.
  An idea for later: a job that builds and publishes it when the game's "maintenance ended" announcement is posted.
- Turning a character painting into a skin later, once the ship list has its ship (on the details page, or a check over
  the library after the list is updated). Not needed while leaving the mod out and importing it again works.
