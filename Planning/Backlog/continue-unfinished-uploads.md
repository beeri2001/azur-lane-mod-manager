# Continue an unfinished upload where it stopped

- **Status:** To do
- **Origin:** user, 2026-10-18, while building the import's unfinished uploads
- **Related:** [../desktop-app.md](../desktop-app.md) (step 3, the import, parts 5 and 6), [../importer.md](../importer.md)

## What

A failed mod is kept on this PC and can be checked and uploaded again, also after a restart (step 3, part 6). Uploading
it again sends the whole mod as a new draft: the draft a failed upload left on the mod server is dropped first, even
when most of its files had arrived.

## Open

- Continue such a draft instead: the mod server lists which files arrived, with their hashes, and the app would send
  only the rest, from the kept mod's source paths on this PC.
- What happens when a kept mod's files changed or are gone on this PC by then (now: the upload fails again, with "one of
  its files could not be read").
