# Tell a file's game file from what is inside the bundle

- **Status:** Done (2026-10-22): the details page and the importer use it. The reading is
  `UnityBundleIdentityReader` in the `Bundles` project: every bundle names its game path inside it, and mods keep it
- **Origin:** user, 2026-10-19, while planning the files of the desktop app's mod editing
- **Related:** [bundle-contents-research.md](bundle-contents-research.md), [../desktop-app.md](../desktop-app.md), [determine-ship-from-files.md](determine-ship-from-files.md),
  [importer-format-detection.md](importer-format-detection.md)

## What

When a file is dropped on a mod's details page as a new file (step 4, part 3 of [../desktop-app.md](../desktop-app.md)),
or imported, the app has to know which game file it is. Before this item that came from the file's name and from the
directory it was in (a game directory such as `live2d/` gave its game directory); otherwise the user picked the game
directory.

Once the apps inspect the bundles themselves, the game file could perhaps be told from what is inside the bundle (its
asset names or paths), also for a file that was renamed or dropped without its game directory.

## Done

- `UnityBundleIdentityReader` reads what a bundle says about itself through AssetsTools.NET: its bundle name, which is its
  game path (`painting/duyisibao`), the name of its Unity file (the CAB name), the Unity version, the CAB names of the
  bundles it depends on, and the paths of its assets. LZ4 bundles are read block by block; LZMA ones (about a quarter of
  the game's) are unpacked in memory. A file that is not a bundle, cannot be opened or cannot be read says so.
- Tried on 1,123 bundles of the game and of mods (both Unity versions the game uses, LZ4 and LZMA): every one read, about
  5 ms a file on average.
- Tests write their own small bundles (no game files in the repository) and have the library pack them as LZ4 and LZMA.
- The details page (2026-10-22, decided by the user): an added file goes to the game path its bundle names and replaces
  the mod's file with that path, with an orange note on its row when its name or game directory says otherwise. The
  rows' Replace (and drop) and the game directory choice are gone. A file that is not a bundle, is damaged or cannot be
  opened is a row of its own with the problem in red, and the mod cannot be saved until it is removed; no dialog. Rows
  show the whole game path and the size on one line. See step 4, part 3 of [../desktop-app.md](../desktop-app.md).
- The importer (2026-10-22, decided by the user): the planner reads every bundle before it recognizes the layouts, with
  a count on the import screen ("Reading the bundles: 120 of 480"). A bundle goes to the game path it names, and
  belongs to the skin its own name says, so a renamed file, a file in another game directory and a loose bundle all go
  where they belong; the review notes a file named otherwise. A file that is not a bundle, is damaged, cannot be opened
  or names the same game path as another file of its mod is left out of the mod and listed with the reason, and the
  mod waits for the user's approval; a mod left without files is not proposed. The review's game directory choice is
  gone, with the failed uploads' chosen directory. See "How it works" in [../importer.md](../importer.md).

## Open

- The same inspection could tell the ship ([determine-ship-from-files.md](determine-ship-from-files.md)) and how a skin is
  animated.
