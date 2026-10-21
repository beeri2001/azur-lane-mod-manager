# Continue an unfinished upload where it stopped

- **Status:** To do
- **Origin:** user, 2026-10-18, while building the import's unfinished uploads
- **Related:** [../desktop-app.md](../desktop-app.md) (step 3, the import, parts 5 and 6), [../importer.md](../importer.md)

## What

A failed mod is kept on this PC and can be checked and uploaded again, also after a restart (step 3, part 6). Uploading
it again sends the whole mod as a new draft: the draft a failed upload left on the mod server is dropped first, even
when most of its files had arrived.

Decided (user, 2026-10-21): continue such a draft instead: the mod server lists which files arrived, with their
hashes, and the app sends only the rest, from the kept mod's source paths on this PC. A file that arrived but differs on
this PC now (its hash) is sent again; a file that is gone on this PC fails the upload as now ("one of its files could
not be read"). Step 7.8 of [../desktop-app.md](../desktop-app.md).

## Open

- Whether the mod server's draft already lists its arrived files with their hashes, or needs a route for it.
