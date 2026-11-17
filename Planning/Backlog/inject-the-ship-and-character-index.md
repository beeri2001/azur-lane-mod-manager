# Give the painting and ship finders the ships and characters instead of passing them along

- **Status:** In progress (2026-11-17): the parts read the ships and characters from the injected service; the
  importer's parts are still created by `ImportPlanner` itself instead of through dependency injection
- **Origin:** user, 2026-11-15, reviewing the characters change: `ShipOrCharacterFinder` takes a `ShipAndCharacterIndex`
  in each of its methods only to pass it along to `PaintingGroupFinder`
- **Related:** [import-characters-that-are-not-ships.md](import-characters-that-are-not-ships.md),
  [../importer.md](../importer.md)

## What

`PaintingGroupFinder`, `ShipOrCharacterFinder`, `BundleGrouper`, `SplitModImageMatcher`, `SkinNameAdder`, the
recognizers and `ImportPlanner.Plan` all took the ships and characters (`ShipAndCharacterIndex`, `ShipIndex` before) as
a parameter of each method, and many of them only handed it on to the next. So did the mod search, the name formatter,
the ship picker's chooser, the import review's filter, and the cards and pages that call them. Services elsewhere get
what they use injected.

## Done (2026-11-17): the service is injected where the index is used

The user chose plain injection (user, 2026-11-17: "attempt to just inject them in to the actual services that need
them, which is how injection would normally be used").

- `ShipAndCharacterService` is injected into each part that reads the ships or characters: `PaintingGroupFinder`,
  `ShipOrCharacterFinder`, `BundleGrouper`, `SplitModImageMatcher`, `SkinNameAdder`, `ImportPlanner`, `ModSearch`,
  `ModShipOrCharacterChooser` and `ShipOrCharacterNameFormatter`. Each reads its `Index` where it uses it.
- What only handed the index on lost the parameter: the recognizers (`IDirectoryRecognizer.Recognize`),
  `ReviewedModFilter`, the desktop app's `EditedModDetails`, `EditedModFileAdder`, `ShipOrCharacterPicker` and
  `ReviewedModItem`, `ModCard`, and the phone's `ModListItem`. A page that hears `ShipsAndCharactersChanged` asks its
  cards to show their names again; they read the new index themselves.
- `ImportPlanner.Plan` throws `InvalidOperationException` while the service knows no ships (an `ArgumentException`
  for the parameter before).
- The tests give a part its ships through a real service: `TestShipsAndCharacters.CreateService()`, or
  `CreateService(ships)` for a test's own ships, and `TestImportPlanner.Create()` for a planner.

### What this gives up

One plan no longer holds one version of the ships from its start to its end: a new version that arrives while a plan
runs is used from then on. A new version holds the ships of the one before, a new version during a plan is rare, and
the user can plan again; so this was accepted instead of handing each run a copy. A method that looks up several
bundles at once (`PaintingGroupFinder.FindGroups`) reads the index once, so its bundles are not split over two
versions; the other finders read it per bundle.

## Next: the importer's parts through dependency injection

`ImportPlanner` creates its parts itself (`new PaintingGroupFinder(...)`, the recognizers and the rest), and
`BundlePreviewCreator` its own `BundleNameParser`. The user, 2026-11-17: "Lines like this are wrong as well right?
... They should be created through DI?"

- The importing project registers its parts itself, as the catalogs do (`AddShipCatalog` and the others): an
  `AddImporting()` extension, so the internal parts stay internal.
- The recognizers' order matters, and the planner's first directory skips one of them; that order stays in one place.
- The tests keep creating a planner through `TestImportPlanner`, which then builds it from the same registrations.
