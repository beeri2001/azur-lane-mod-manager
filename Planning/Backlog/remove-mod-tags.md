# Remove the tags of mods

- **Status:** Done (2026-11-14)
- **Origin:** user, 2026-11-14
- **Related:** [mod-type-subcategory-and-tags-overlap.md](mod-type-subcategory-and-tags-overlap.md),
  [export-and-import-own-format.md](export-and-import-own-format.md)

## What

Mods had tags: words of the user's own, added on the desktop app's details page or to several selected mods at once,
shown on both apps' details pages and searched. They were added before the suite could tell a mod's type, subtype and
ships from its files; now that it does, the tags add nothing, and they go (user).

## Done

- `ModDetails.Tags` is gone, and with it the tags of mods, drafts, edits and metadata files; search no longer looks in
  them.
- Migrations drop the columns: `Mods.Tags` and `ModDrafts.Tags` in the mod catalog, `ProposedMods.ModDraft_Tags` in the
  desktop app's failed uploads; the drops are approved in each database's tests. The tags already entered are lost with
  them (user: fine while the repository is private).
- A metadata file exported while mods had tags still lists them; the reader leaves them out, and the format stays
  version 1 (a test reads such a file).
- Desktop app: the tags field on the details page, and the selection bar's Add tag (`ModEditService.AddTagAsync`, the
  `ModsEdited` event and the `AddTag` progress kind) are gone.
- Android app: the tags row on the details page is gone.
- The texts for tags, and the `Tag` icon, are gone.
- Tests that used tags as an example of a changed list now use the authors.
