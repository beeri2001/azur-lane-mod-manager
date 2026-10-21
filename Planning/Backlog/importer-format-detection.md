# Importer: recognize formats by itself, and import mixed directories

- **Status:** Done: the planner (2026-10-04, `ImportPlanner`); the old formats are removed and the test import command
  uses the planner (2026-10-06); the desktop app's import screen and review use it (2026-10-18), and it recognizes the
  suite's own format too (2026-10-20, `MetadataFileRecognizer`) ([design](../importer.md),
  [tests](../Tasks/importer-tests.md), [implementation](../Tasks/importer-implementation.md),
  [../desktop-app.md](../desktop-app.md) steps 3 and 6)
- **Origin:** user, 2026-09-29 (while planning the importer tests): the importer should recognize several formats, and
  even import one directory that holds mods in several formats
- **Related:** [importer-real-world-problems.md](importer-real-world-problems.md),
  [import-and-remove-through-the-api.md](import-and-remove-through-the-api.md),
  [importing-into-own-project.md](importing-into-own-project.md), the importer tests in
  [../Tasks/tests-core-mvvm-data.md](../Tasks/tests-core-mvvm-data.md)

## What

Before the planner, the caller picked one format for a whole directory (`import <format> <directory>`, `IModFolderFormat.Discover(root)`).
The wish is a flexible importer that works out the format by itself: point it at a single mod or at a whole mod-pack,
and it goes through the directories and files, decides which format each part is in, and imports everything it recognizes,
even when one mod-pack mixes several formats (for example skin directories next to loose loading screens).

## Likely consequences

- Formats have to recognize their own layout ("this directory or file is mine"), instead of being told to read a directory.
- Something has to walk a mod-pack and hand each part to the format that recognizes it, possibly down to single files.
- Open questions: two formats claiming the same files, files no format recognizes (report them rather than drop them
  silently), and whether a single mod and a whole mod-pack go through the same path.
- `IModFolderFormat`, `ModImporter` and the future desktop import will probably change shape. The importer tests in the
  first test task are kept simple on purpose, because they will likely be rewritten with this design.

## Open points

- The design is in [../importer.md](../importer.md); its open points are listed there. The problems found with real
  downloaded mods are in [importer-real-world-problems.md](importer-real-world-problems.md).
