# Delete dangling files when a mod is removed

- **Status:** Done (2026-09-26)
- **Origin:** found by the edge-case tests, 2026-09-25
- **Related:** [api.md](../api.md), [import-and-remove-through-the-api.md](import-and-remove-through-the-api.md)

## What

`remove` (the Api's command) used to delete the catalog entry first and the mod's directory second. If the directory could not
be deleted (a file in use, for example while the phone is downloading it), the entry was gone and the files stayed behind
silently as an orphan directory.

## Done

- **Order (2026-09-25):** the files are deleted first now. When one cannot be deleted, the command says so, exits with an
  error and the mod stays in the catalog, so it can be run again (tested with a locked file).
- **Stale directories (2026-09-26):** two Api endpoints. `GET /stale-directories` lists the directories in the mod library
  that no mod in the catalog points to and that nothing has written to for 10 minutes; `DELETE /stale-directories` deletes
  them. The caller passes nothing: the Api decides, and deletes exactly what the `GET` lists (both use one method, so they
  cannot disagree). A directory that cannot be deleted is reported with its reason and does not stop the others. Only a
  directory directly inside the library is ever deleted. The 10 minutes protect an import that is still running.

## Tested

On the 5-mod test catalog, through the running Api: nothing stale; one stale directory; a fresh one and an old one that
contains a recent file are left alone; a stale directory with a file in use is reported while the others are deleted; the
names from `GET` equal deleted plus failed; a fresh directory is deleted after it has been quiet for 12 minutes; the real
mods are never listed or touched.

## Notes

- A directory that was only partly deleted counts as recently written (deleting a file updates the directory's time), so it
  is listed again after 10 minutes. This is on purpose: it errs on the side of deleting too little.
- No login: the Api relies on the local network. See [auth-and-pairing.md](auth-and-pairing.md).
