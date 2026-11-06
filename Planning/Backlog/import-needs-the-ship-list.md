# The import does not plan without the ship list

- **Status:** Done (2026-11-06): see "Done"
- **Origin:** user, 2026-11-06, from importing a directory that holds several skins of one ship without a ship list
- **Related:** [ship-list-lags-behind-the-game.md](ship-list-lags-behind-the-game.md),
  [fetched-resources-and-older-versions.md](fetched-resources-and-older-versions.md),
  [determine-ship-from-files.md](determine-ship-from-files.md), [../importer.md](../importer.md)

## What

`ImportPlanner.Plan` takes a `ShipIndex`, and plans without complaint when it holds no ships: `PaintingGroupFinder`
then groups each bundle by its base name only, without a ship. The plan comes out different from the one with a ship list,
and nothing tells the user:

- The two keys of a linked skin (Dual-Form, double voice, ASMR: `ShipSkin.MainPaintingKey`) become two mods instead of
  one. Seen with a directory of three Vicksburg skins: split into three mods, where the ship list makes two.
- No mod gets a ship, so every skin needs its ship chosen by hand, from a search box with no ships in it.
- No story painting is recognized (`SkinShipFinder` only checks when there are ships).

The desktop app plans with `ShipService.Index` (`ImportViewModel.ImportAsync`, and `ImportReviewViewModel` for "Import
again"), which is empty until the ships come from the Api, and stays empty when the Api has none (a fresh install whose
fetch failed or was refused). The prototyping app's `import` command plans with the ships of its data directory, which
are none when the ship catalog's schema is older than the build's.

## Decided (user, 2026-11-06)

- The planner itself refuses: the planner depends on the ships, and that it plans without them is the mistake.
  `ImportPlanner.Plan` throws an `ArgumentException` for a `ShipIndex` without ships, and the overloads that plan with no
  ships are removed. Keeping them only because the tests use them would be backwards.
- The desktop import refuses right away, with a problem line on the import page saying the ship and skin lists are not
  there yet and why the import needs them; it does not wait for them. "Import again" in the review refuses the same way.
- The prototyping app's `import` command stops with a message when its data directory has no ships.
- The tests plan with ships: `TestShips` gets the ships of every painting key the tests use as a real skin, so those
  stay skins, as in the game. Expectations change only where knowing the ships changes the result (mostly the names of
  split mods, which become "Ship - Skin"); each changed expectation is listed for the user before the commit. Tests that
  use names no ship has on purpose keep them.

## Done (2026-11-06)

- `ImportPlanner.Plan` throws an `ArgumentException` for a `ShipIndex` without ships; its two overloads without a
  `ShipIndex` are gone.
- The import page shows `DisplayableText.Import.NoShipList` as its problem line when `ShipService.Index` has no ships, and
  "Import again" shows it in an alert.
- The prototyping app's `import` command stops with exit code 1 and says to start the Api on the data directory first.
- `TestShips` has the real ships of every painting key the importing tests use as a skin (Northampton II, Massachusetts,
  Cheshire, Taihou, Akashi, Kashino, Ibuki, Admiral Zenker, Chapayev, Alsace, Jean Bart, Amity), and a few made-up
  Akashi keys for the base-name tests. Every planner test plans with it; the tests of planning without ships are gone, and
  a test checks the refusal.
- `PaintingGroupFinder` and `SkinShipFinder` keep their handling of an empty `ShipIndex`: the desktop's mod editing
  still uses them.

## Not this item

- A list that is there but older than the game: see [ship-list-lags-behind-the-game.md](ship-list-lags-behind-the-game.md).
