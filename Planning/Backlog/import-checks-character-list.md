# The import does not check the character list

- **Status:** Done (2026-12-06): the import stops while the app knows no ships or no characters, with a text that names
  both lists
- **Origin:** user, 2026-12-06, importing a large set of files from Android into a mod server on a new data directory:
  every painting of TB became a mod of its own
- **Related:** [import-needs-the-ship-list.md](import-needs-the-ship-list.md),
  [import-characters-that-are-not-ships.md](import-characters-that-are-not-ships.md),
  [ship-list-lags-behind-the-game.md](ship-list-lags-behind-the-game.md)

## What

The import needs the game's ships and characters, which the mod server fetches (`ships.json`, `characters.json`). It
stopped only when the ship list was empty: the import's start (`ImportViewModel`), the re-import in the review
(`ImportReviewViewModel`) and `ImportPlanner` all checked `Index.Ships.Ships.Count == 0`. None of them checked the
character list.

Found when the mod server had a ship list but its character list was empty, because its fetch had failed
(`/fetchable-resources/versions`: `characters.json` with no version, last fetch "Unreachable"). The import went ahead,
and TB, Navi and Explorer paintings were no longer known as a character's: each painting became a character painting to
check of its own, instead of one mod per character and outfit.

The version check the import runs first (`FetchableResourceVersionService.CheckAsync`) does not catch this. It does
nothing when no mod server is found or it cannot be reached, reading a list that changed keeps the old one when it fails,
and a mod server that never fetched a list reports no version, so there is no change to read. Only a check of the lists
themselves tells that one is missing.

## Done (2026-12-06)

- `ShipAndCharacterIndex.HasShipsAndCharacters`: true only when both lists hold some.
- `ImportPlanner.Plan` throws an `InvalidOperationException` while it is false; the import's start and the re-import show
  `DisplayableText.Import.NoShipOrCharacterList` (was `NoShipList`), which names both lists and where the mod server
  shows what it holds.
- The tests that plan with a character the list does not know now plan with a made-up character
  (`TestCharacters.OtherCharacterIndex`) instead of an empty list; a test checks the refusal without characters.

## Later, if users run into it

- Whether the mod server's lists are the latest ones: after a failed fetch it keeps its last list and cannot tell whether
  GitHub has a newer one (`FetchableResourceVersions.LastFetches`). The review could note it, or the import could ask the
  mod server to fetch again first (`/fetchable-resources/refresh`). Not needed for now (user, 2026-12-06).
