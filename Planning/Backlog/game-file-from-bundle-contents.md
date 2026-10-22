# Tell a file's game file from what is inside the bundle

- **Status:** The reading is built (2026-10-22, `UnityBundleIdentityReader` in the `Bundles` project): every bundle names
  its game path inside it, and mods keep it; the details page and the importer do not use it yet
- **Origin:** user, 2026-10-19, while planning the files of the desktop app's mod editing
- **Related:** [bundle-contents-research.md](bundle-contents-research.md), [../desktop-app.md](../desktop-app.md), [determine-ship-from-files.md](determine-ship-from-files.md),
  [importer-format-detection.md](importer-format-detection.md)

## What

When a file is dropped on a mod's details page as a new file (step 4, part 3 of [../desktop-app.md](../desktop-app.md)),
the app has to know which game file it is. For now that comes from the file's name (a name the mod already has replaces
that file) and from the directory it was dropped from (a game directory such as `live2d/` gives its game directory);
otherwise the user picks the game directory.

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

## Open

- Use it: on the details page for a dropped file, and in the importer for every file.
- The same inspection could tell the ship ([determine-ship-from-files.md](determine-ship-from-files.md)) and how a skin is
  animated.
