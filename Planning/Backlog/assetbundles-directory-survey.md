# Survey Azur Lane's AssetBundles directories

- **Status:** To do
- **Origin:** user, 2026-09-27, after finding `loadingbg` holds several dated login/loading variants that rotate rather
  than a single fixed file per slot ("go through all of the directories in Azur Lane's AssetBundles, see what they all
  contain, and see how they are structured")
- **Related:** [importer-real-world-problems.md](importer-real-world-problems.md) (the `loadingbg` finding that prompted
  this), the known game directories in `AzurLaneModManager/Shared/AzurLaneModManager.Core/AzurLaneFiles/AzurLaneFileConstants.cs`
  (`BundleDirectories`) and `KnownGameDirectories.cs`, which the importer uses as its allow-list

## What

`AssetBundles/` on the device has roughly 200 top-level directories (listed once already, 2026-09-27, on MuMu); only a handful
are understood at all (`live2d`, `painting`, `paintingface`, `shipyardicon`, `spinepainting`, `loadingbg`). Go through the
rest directory by directory: what kind of files are in it (single bundles like `loadingbg`, or something else), whether several
files compete for one visible "slot" the way the dated login screens do, whether file names follow a pattern that says what
a file is (a ship id, a date, an event tag), and roughly how big/how many files each directory holds.

## Why

- `TypedBundleFoldersFormat`'s `KnownGameFolders` is a short, hand-picked allow-list; a real survey would show what other
  directories a mod could legitimately target (loading/login already turned out to have a whole rotation, not one file).
- Mod categories beyond skins and loading/login screens (mentioned as "later" in the domain model and use cases) need to
  know which directories they touch before they can be modeled.
- Understanding the rotation pattern (if `loadingbg` is not the only directory that has one) matters for both importing and
  for what "installed" should mean to the user (see the tracking note in [importer-real-world-problems.md]).

## Not decided

Whether this becomes a one-off written report, a script that dumps a structured summary from the device, or reference data
inside the app/importer. Scope it out once the survey itself has something to show.
