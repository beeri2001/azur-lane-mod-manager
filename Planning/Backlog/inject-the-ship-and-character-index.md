# Give the painting and ship finders the ships and characters instead of passing them along

- **Status:** Open (design; not for now, user 2026-11-15)
- **Origin:** user, 2026-11-15, reviewing the characters change: `ShipOrCharacterFinder` takes a `ShipAndCharacterIndex`
  in each of its methods only to pass it along to `PaintingGroupFinder`
- **Related:** [import-characters-that-are-not-ships.md](import-characters-that-are-not-ships.md),
  [../importer.md](../importer.md)

## What

`PaintingGroupFinder`, `ShipOrCharacterFinder`, `BundleGrouper`, `SplitModImageMatcher`, `SkinNameAdder`, the
recognizers and `ImportPlanner.Plan` all take the ships and characters (`ShipAndCharacterIndex`, `ShipIndex` before) as
a parameter of each method, and many of them only hand it on to the next. Services elsewhere get what they use injected.

The index is a parameter because it changes while the app runs: a new version of the ships or characters is a new
index (`ShipAndCharacterService`), and one plan has to use one version from its start to its end.

## To decide

- Inject `ShipAndCharacterService` and read its `Index` once per plan or edit, or keep a parameter only at the entry
  points (`ImportPlanner.Plan`, the details page's file adder) and hand the parts an object that holds the index for
  that one run.
- How the tests then give a part its ships and characters (today they pass `TestShipsAndCharacters.Index`).
