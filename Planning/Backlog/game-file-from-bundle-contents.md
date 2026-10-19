# Tell a file's game file from what is inside the bundle

- **Status:** Idea; not known yet whether it can be done
- **Origin:** user, 2026-10-19, while planning the files of the desktop app's mod editing
- **Related:** [../desktop-app.md](../desktop-app.md), [determine-ship-from-files.md](determine-ship-from-files.md),
  [importer-format-detection.md](importer-format-detection.md)

## What

When a file is dropped on a mod's details page as a new file (step 4, part 3 of [../desktop-app.md](../desktop-app.md)),
the app has to know which game file it is. For now that comes from the file's name (a name the mod already has replaces
that file) and from the directory it was dropped from (a game directory such as `live2d/` gives its game directory);
otherwise the user picks the game directory.

Once the apps inspect the bundles themselves, the game file could perhaps be told from what is inside the bundle (its
asset names or paths), also for a file that was renamed or dropped without its game directory.

## Open

- Whether a bundle holds enough to tell its game directory and name, reliably.
- The same inspection could tell the ship ([determine-ship-from-files.md](determine-ship-from-files.md)) and how a skin is
  animated.
