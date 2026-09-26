# Delete dangling files when a mod is removed

- **Status:** Order fixed (2026-09-25); finding orphan folders still open
- **Origin:** found by the edge-case tests, 2026-09-25
- **Related:** [api.md](../api.md)

## What

`remove` (the Api's command) used to delete the catalog entry first and the mod's folder second. If the folder could not
be deleted (a file in use, for example while the phone is downloading it), the entry was gone and the files stayed behind
silently as an orphan folder.

## Done

The files are deleted first now. When one cannot be deleted, the command says so, exits with an error and the mod stays
in the catalog, so it can be run again (tested with a locked file).

## Open points

Make it possible to find and delete folders that no catalog entry points to (the test runs left one behind on
2026-09-25). For example an Api command that lists them and deletes them on request.
